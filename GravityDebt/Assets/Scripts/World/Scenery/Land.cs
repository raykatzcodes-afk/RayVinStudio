using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>What the country beside the track does as it goes away from it.</summary>
    internal enum LandForm { Flat, Rolling, Steep, Dunes, Sea, Fen, Cliffs, Cave, Deep, Sky }

    /// <summary>
    /// The ground round a district as a grid of heights: level with the edge of the track beside it, always below what
    /// is ridden, and rolling away to the horizon. Pure numbers; LandMesh draws it. Nothing here collides.
    /// </summary>
    internal sealed class Land
    {
        public const float Cell = 2f, Reach = 46f, NoWater = -10000f;
        const float FarCell = 9f;

        public readonly DistrictPlan Plan;
        public readonly LandForm Form;
        public readonly List<List<BorderPoint>> Lines = new List<List<BorderPoint>>();
        public readonly List<BorderPoint> Edges = new List<BorderPoint>();
        public int Nx { get; private set; }
        public int Nz { get; private set; }
        public float X0 { get; private set; }
        public float Z0 { get; private set; }
        readonly float seedX, seedZ, ponds;
        /// <summary>Per grid point: land height, distance to the nearest edge (0 on the track), lowest deck over it (NaN if none), water level.</summary>
        public float[] Height, Away, Deck, Water;
        int[] source;
        readonly List<Vector3> path = new List<Vector3>();
        readonly SpotSet taken = new SpotSet();
        /// <summary>Points about a metre apart on everything ridden, linked by grid cell.</summary>
        readonly List<Vector3> decks = new List<Vector3>();
        readonly List<int> nextDeck = new List<int>();
        /// <summary>Which of them lie well inside the edges.</summary>
        readonly List<bool> inner = new List<bool>();
        int[] firstDeck;

        public bool Floats => Form == LandForm.Sky;

        public Land(DistrictPlan plan, LandForm form, float ponds, int seed)
        {
            Plan = plan;
            Form = form;
            this.ponds = ponds;
            var rng = new System.Random(seed ^ 0x3f1a);
            seedX = (float)rng.NextDouble() * 500f + 1000f;
            seedZ = (float)rng.NextDouble() * 500f + 1000f;
            Border.Trace(plan, Lines, Edges);
            float x1 = float.MinValue, z1 = float.MinValue;
            X0 = Z0 = float.MaxValue;
            foreach (var s in plan.Track)
            {
                X0 = Mathf.Min(X0, s.Position.x); x1 = Mathf.Max(x1, s.Position.x);
                Z0 = Mathf.Min(Z0, s.Position.z); z1 = Mathf.Max(z1, s.Position.z);
            }
            const float margin = Reach + 24f;
            X0 -= margin; Z0 -= margin;
            Nx = Mathf.CeilToInt((x1 + margin - X0) / Cell) + 1;
            Nz = Mathf.CeilToInt((z1 + margin - Z0) / Cell) + 1;
            float along = -100f;
            foreach (var s in plan.Track) if (s.Along - along >= FarCell || s.Along < along) { path.Add(s.Position); along = s.Along; }
            Fill();
        }

        // ---- asking ----

        int Index(float x, float z) => Mathf.Clamp(Mathf.RoundToInt((z - Z0) / Cell), 0, Nz - 1) * Nx + Mathf.Clamp(Mathf.RoundToInt((x - X0) / Cell), 0, Nx - 1);

        float Sample(float[] field, float x, float z)
        {
            float u = Mathf.Clamp((x - X0) / Cell, 0f, Nx - 1.001f), v = Mathf.Clamp((z - Z0) / Cell, 0f, Nz - 1.001f);
            int i = (int)u, j = (int)v, k = j * Nx + i;
            u -= i; v -= j;
            // The same split as the drawn triangles, so things stand on what is seen.
            if (((i + j) & 1) == 0)
                return u > v ? field[k] + (field[k + 1] - field[k]) * u + (field[k + Nx + 1] - field[k + 1]) * v
                    : field[k] + (field[k + Nx] - field[k]) * v + (field[k + Nx + 1] - field[k + Nx]) * u;
            return u + v < 1f ? field[k] + (field[k + 1] - field[k]) * u + (field[k + Nx] - field[k]) * v
                : field[k + Nx + 1] + (field[k + Nx] - field[k + Nx + 1]) * (1f - u) + (field[k + 1] - field[k + Nx + 1]) * (1f - v);
        }

        public bool Holds(float x, float z) => x > X0 + Cell && z > Z0 + Cell && x < X0 + (Nx - 2) * Cell && z < Z0 + (Nz - 2) * Cell;
        public float HeightAt(float x, float z) => Holds(x, z) ? Sample(Height, x, z) : FarHeight(x, z);
        /// <summary>Clear distance to the nearest thing ridden, on the safe side.</summary>
        public float Room(float x, float z) => Holds(x, z) ? Sample(Away, x, z) - 0.35f : Reach;
        /// <summary>Level distance to the nearest thing ridden, up to 6 m, never more than the truth.</summary>
        public float ToDeck(float x, float z)
        {
            const int span = 3;
            int i = Mathf.RoundToInt((x - X0) / Cell), j = Mathf.RoundToInt((z - Z0) / Cell);
            float best = 36f;
            for (int b = Mathf.Max(0, j - span); b <= Mathf.Min(Nz - 1, j + span); b++)
                for (int a = Mathf.Max(0, i - span); a <= Mathf.Min(Nx - 1, i + span); a++)
                    for (int k = firstDeck[b * Nx + a]; k >= 0; k = nextDeck[k])
                    {
                        float dx = decks[k].x - x, dz = decks[k].z - z;
                        best = Mathf.Min(best, dx * dx + dz * dz);
                    }
            return Mathf.Sqrt(best) - 0.55f;
        }

        /// <summary>Whether this point hangs or stands where riders are: over a deck, well inside its edges.</summary>
        public bool InTheWay(Vector3 p)
        {
            int i = Mathf.RoundToInt((p.x - X0) / Cell), j = Mathf.RoundToInt((p.z - Z0) / Cell);
            for (int b = Mathf.Max(0, j - 1); b <= Mathf.Min(Nz - 1, j + 1); b++)
                for (int a = Mathf.Max(0, i - 1); a <= Mathf.Min(Nx - 1, i + 1); a++)
                    for (int k = firstDeck[b * Nx + a]; k >= 0; k = nextDeck[k])
                    {
                        if (!inner[k]) continue;
                        float dx = decks[k].x - p.x, dz = decks[k].z - p.z, up = p.y - decks[k].y;
                        // Eaves and boughs keep a little further back than a fence does.
                        if (up > 0.5f && up < 3.8f && dx * dx + dz * dz < (up > 1.9f ? 1.6f : 0.95f)) return true;
                    }
            return false;
        }

        void Remember(Vector3 p, bool inside = false)
        {
            inner.Add(inside);
            int k = Index(p.x, p.z);
            decks.Add(p); nextDeck.Add(firstDeck[k]); firstDeck[k] = decks.Count - 1;
        }

        public bool IsWet(float x, float z) { int i = Index(x, z); return Water[i] > Height[i] - 0.15f; }
        public float WaterAt(float x, float z) => Water[Index(x, z)];

        /// <summary>Claims a round spot if nothing else has it.</summary>
        public bool Claim(float x, float z, float r)
        {
            if (!taken.IsFree(x, z, r)) return false;
            taken.Add(x, z, r);
            return true;
        }

        public bool IsFree(float x, float z, float r) => taken.IsFree(x, z, r);
        public void Take(float x, float z, float r) => taken.Add(x, z, r);

        // ---- making ----

        /// <summary>Pieces that stand up on something keep the ground this far down.</summary>
        float Sink(RouteModule m)
        {
            switch (m.Kind)
            {
                case ModuleKind.Rooftops: return 5f;
                case ModuleKind.BridgeSpan: return 3.8f;
                case ModuleKind.Battlement: return 2.4f;
                case ModuleKind.Highway: return 1.2f;
                case ModuleKind.Pier: return Form == LandForm.Sea ? 0.6f : 1.6f;
                case ModuleKind.Branch: case ModuleKind.CanopyDecks: return 2.8f;
                default: return m.Look == Look.Timber ? 1.2f : 0f;
            }
        }

        void Fill()
        {
            int n = Nx * Nz;
            Height = new float[n]; Away = new float[n]; Deck = new float[n]; Water = new float[n];
            source = new int[n];
            var pit = new float[n];
            var sink = new float[Plan.Modules.Count];
            for (int i = 0; i < sink.Length; i++) sink[i] = Sink(Plan.Modules[i]);
            for (int i = 0; i < n; i++) { Away[i] = float.MaxValue; Deck[i] = float.NaN; source[i] = -1; pit[i] = float.MaxValue; Water[i] = NoWater; }
            firstDeck = new int[n];
            for (int i = 0; i < n; i++) firstDeck[i] = -1;
            StampDecks(pit);
            foreach (var e in Edges) Remember(e.Position);
            Spread();

            // The level the track leaves its surroundings at.
            var level = new float[n];
            for (int j = 0; j < Nz; j++)
                for (int i = 0; i < Nx; i++)
                {
                    int k = j * Nx + i;
                    if (Deck[k] == Deck[k]) { Away[k] = 0f; level[k] = Deck[k]; continue; }
                    if (Away[k] > Reach + 20f || source[k] < 0) { level[k] = PathHeight(X0 + i * Cell, Z0 + j * Cell); continue; }
                    var e = Edges[source[k]];
                    float near = e.Position.y - sink[e.Module], t = Mathf.SmoothStep(0f, 1f, (Away[k] - 7f) / 22f);
                    level[k] = t <= 0f ? near : Mathf.Lerp(near, PathHeight(X0 + i * Cell, Z0 + j * Cell), t);
                }
            Limit(level, 0.95f);
            Smooth(level, 3);

            for (int j = 0; j < Nz; j++)
                for (int i = 0; i < Nx; i++)
                {
                    int k = j * Nx + i;
                    float x = X0 + i * Cell, z = Z0 + j * Cell, h;
                    bool under = Deck[k] == Deck[k];
                    if (under) h = Deck[k] - 0.6f - sink[Mathf.Max(0, source[k] < 0 ? 0 : Edges[source[k]].Module)] * 0.6f;
                    else
                    {
                        var e = source[k] >= 0 ? Edges[source[k]] : default;
                        h = level[k] + Profile(Away[k], x, z, e.Side, e.Kind == EdgeKind.Open);
                        // Next to the track: under every deck that touches this cell, or its corners would poke through.
                        if (Away[k] < Cell * 1.6f)
                        {
                            float low = float.MaxValue;
                            for (int b = -1; b <= 1; b++)
                                for (int a = -1; a <= 1; a++)
                                {
                                    int q = Mathf.Clamp(j + b, 0, Nz - 1) * Nx + Mathf.Clamp(i + a, 0, Nx - 1);
                                    if (Deck[q] == Deck[q]) low = Mathf.Min(low, Deck[q]);
                                }
                            if (low < float.MaxValue && e.Kind != EdgeKind.Wall && e.Kind != EdgeKind.Quarter && e.Kind != EdgeKind.Bank && e.Kind != EdgeKind.Terrace) h = Mathf.Min(h, low - 0.22f);
                        }
                    }
                    Height[k] = Mathf.Min(h, pit[k]);
                    Water[k] = WaterLevel(k, x, z, level[k], pit[k]);
                }
            // Two metres is coarse for a steep roller: wherever the land still cuts through a deck, press its corners down.
            for (int round = 0; round < 8; round++)
                foreach (var p in decks)
                {
                    if (!Holds(p.x, p.z)) continue;
                    float over = Sample(Height, p.x, p.z) - (p.y - 0.36f);
                    if (over <= 0f) continue;
                    over *= 1.4f;
                    int k = (int)((p.z - Z0) / Cell) * Nx + (int)((p.x - X0) / Cell);
                    Height[k] -= over; Height[k + 1] -= over; Height[k + Nx] -= over; Height[k + Nx + 1] -= over;
                }
            // Water never stands on a deck.
            foreach (var p in decks)
            {
                if (!Holds(p.x, p.z)) continue;
                int k = (int)((p.z - Z0) / Cell) * Nx + (int)((p.x - X0) / Cell);
                foreach (int q in new[] { k, k + 1, k + Nx, k + Nx + 1 }) if (Water[q] > NoWater) Water[q] = Mathf.Min(Water[q], p.y - 0.3f);
            }
            // Pools reach a little under their banks, so no edge of the sheet shows.
            for (int round = 0; round < 2; round++)
            {
                var before = (float[])Water.Clone();
                for (int j = 1; j < Nz - 1; j++)
                    for (int i = 1; i < Nx - 1; i++)
                    {
                        int k = j * Nx + i;
                        if (before[k] > NoWater || Away[k] <= 0f) continue;
                        float w = Mathf.Max(Mathf.Max(before[k - 1], before[k + 1]), Mathf.Max(before[k - Nx], before[k + Nx]));
                        if (w > NoWater) Water[k] = w;
                    }
            }
        }

        float WaterLevel(int k, float x, float z, float level, float pit)
        {
            if (Form == LandForm.Sea) return level - 1.35f;
            if (Form == LandForm.Sky) return NoWater;
            if (pit < 1e6f && Form != LandForm.Dunes && Form != LandForm.Steep) return pit + 1.1f;
            if (Form == LandForm.Fen) return level - 0.75f;
            return ponds > 0f && Away[k] > 2f ? level - 0.55f : NoWater;
        }

        void StampDecks(float[] pit)
        {
            void Deckat(Vector3 p, bool inside)
            {
                int k = Index(p.x, p.z);
                Remember(p, inside);
                if (Deck[k] != Deck[k] || p.y < Deck[k]) Deck[k] = p.y;
                Away[k] = 0f;
            }
            foreach (var m in Plan.Modules)
            {
                if (m.IsHub)
                {
                    float reach = m.HubHalf + 3.4f;
                    for (float x = -reach; x <= reach; x += 1.2f)
                        for (float z = -reach; z <= reach; z += 1.2f)
                        {
                            bool bowl = m.Bowl && Mathf.Abs(x) < m.HubHalf - 2f && Mathf.Abs(z) < m.HubHalf - 2f;
                            Deckat(m.ToDistrict(new Vector3(x, bowl ? -1.7f : 0f, z + m.HubHalf)), Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < m.HubHalf - 0.7f);
                        }
                    continue;
                }
                foreach (var strip in m.Strips)
                {
                    for (float z = 0f; z <= m.Length; z += 1f)
                    {
                        float at = Mathf.Min(z, m.Length);
                        if (at < strip.Start || at > strip.End) continue;
                        float half = strip.Half.At(at), centre = strip.Centre.At(at);
                        bool hole = false;
                        foreach (var gap in strip.Gaps) if (at > gap.Start + 0.4f && at < gap.End - 0.4f) hole = true;
                        if (hole)
                        {
                            float rim = strip.ProfileAt(at);
                            for (float x = -half - 9f; x <= half + 9f; x += 1f)
                            {
                                Vector3 p = m.ToDistrict(new Vector3(centre + x, rim, at));
                                int k = Index(p.x, p.z);
                                float shallow = Mathf.Max(0f, Mathf.Abs(x) - half - 3f) * 0.45f;
                                pit[k] = Mathf.Min(pit[k], p.y - 3.6f + shallow);
                            }
                            continue;
                        }
                        float left = Lip(strip.Left), right = Lip(strip.Right);
                        if (strip.Section == SectionKind.Tube) left = right = strip.Rise(at) * 0.5f;
                        for (float x = -half - left; x <= half + right + 0.01f; x += 1f)
                        {
                            float u = Mathf.Clamp(x / half, -1f, 1f), y = strip.Section == SectionKind.Tube ? strip.ProfileAt(at) - 0.6f : strip.Point(at, u).y;
                            Deckat(m.ToDistrict(new Vector3(centre + x, y, at)), Mathf.Abs(x) < half - 0.6f);
                        }
                        // The steps above seldom land just inside the edges, where it matters most what is in the way.
                        if (strip.Section != SectionKind.Tube && half > 1.5f)
                            foreach (float side in new[] { -1f, 1f }) { float u = side * (half - 0.65f) / half; Remember(m.ToDistrict(new Vector3(centre + u * half, strip.Point(at, u).y, at)), true); }
                    }
                }
            }
            // A deck passing over a gap's floor wins nothing: pits only matter where no lower road is.
            for (int k = 0; k < pit.Length; k++) if (Deck[k] == Deck[k]) pit[k] = float.MaxValue;
        }

        static float Lip(EdgeKind kind)
        {
            switch (kind)
            {
                case EdgeKind.Wall: return 4.6f;
                case EdgeKind.Bank: case EdgeKind.Quarter: case EdgeKind.Terrace: return 3.1f;
                case EdgeKind.Lip: return 1f;
                default: return 0f;
            }
        }

        /// <summary>Gives every point its nearest edge, passed from neighbour to neighbour.</summary>
        void Spread()
        {
            void Offer(int i, int j, int from)
            {
                if (i < 0 || j < 0 || i >= Nx || j >= Nz) return;
                int k = j * Nx + i;
                Vector3 p = Edges[from].Position;
                float dx = X0 + i * Cell - p.x, dz = Z0 + j * Cell - p.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (source[k] >= 0 && d >= Away[k]) return;
                if (source[k] < 0 && Deck[k] == Deck[k]) { source[k] = from; return; }
                Away[k] = Deck[k] == Deck[k] ? 0f : d;
                source[k] = from;
            }
            for (int e = 0; e < Edges.Count; e++)
            {
                Vector3 p = Edges[e].Position;
                int i = Mathf.FloorToInt((p.x - X0) / Cell), j = Mathf.FloorToInt((p.z - Z0) / Cell);
                bool buried = false;
                for (int b = 0; b <= 1; b++)
                    for (int a = 0; a <= 1; a++)
                    {
                        int k = Mathf.Clamp(j + b, 0, Nz - 1) * Nx + Mathf.Clamp(i + a, 0, Nx - 1);
                        // A lower road runs beneath this edge; the land belongs to that one.
                        if (Deck[k] < p.y - 6.5f) buried = true;
                    }
                if (buried) continue;
                for (int b = 0; b <= 1; b++) for (int a = 0; a <= 1; a++) Offer(i + a, j + b, e);
            }
            for (int round = 0; round < 2; round++)
            {
                for (int j = 0; j < Nz; j++)
                    for (int i = 0; i < Nx; i++)
                    {
                        int k = j * Nx + i;
                        if (i > 0 && source[k - 1] >= 0) Offer(i, j, source[k - 1]);
                        if (j > 0 && source[k - Nx] >= 0) Offer(i, j, source[k - Nx]);
                        if (i > 0 && j > 0 && source[k - Nx - 1] >= 0) Offer(i, j, source[k - Nx - 1]);
                        if (i < Nx - 1 && j > 0 && source[k - Nx + 1] >= 0) Offer(i, j, source[k - Nx + 1]);
                    }
                for (int j = Nz - 1; j >= 0; j--)
                    for (int i = Nx - 1; i >= 0; i--)
                    {
                        int k = j * Nx + i;
                        if (i < Nx - 1 && source[k + 1] >= 0) Offer(i, j, source[k + 1]);
                        if (j < Nz - 1 && source[k + Nx] >= 0) Offer(i, j, source[k + Nx]);
                        if (i < Nx - 1 && j < Nz - 1 && source[k + Nx + 1] >= 0) Offer(i, j, source[k + Nx + 1]);
                        if (i > 0 && j < Nz - 1 && source[k + Nx - 1] >= 0) Offer(i, j, source[k + Nx - 1]);
                    }
            }
        }

        /// <summary>Lowers anything that climbs faster than this from a neighbour, so no road ends up walled in by a higher one.</summary>
        void Limit(float[] h, float slope)
        {
            float s = slope * Cell, t = s * 1.414f;
            for (int round = 0; round < 2; round++)
            {
                for (int j = 0; j < Nz; j++)
                    for (int i = 0; i < Nx; i++)
                    {
                        int k = j * Nx + i; float v = h[k];
                        if (i > 0) v = Mathf.Min(v, h[k - 1] + s);
                        if (j > 0) v = Mathf.Min(v, h[k - Nx] + s);
                        if (i > 0 && j > 0) v = Mathf.Min(v, h[k - Nx - 1] + t);
                        if (i < Nx - 1 && j > 0) v = Mathf.Min(v, h[k - Nx + 1] + t);
                        h[k] = v;
                    }
                for (int j = Nz - 1; j >= 0; j--)
                    for (int i = Nx - 1; i >= 0; i--)
                    {
                        int k = j * Nx + i; float v = h[k];
                        if (i < Nx - 1) v = Mathf.Min(v, h[k + 1] + s);
                        if (j < Nz - 1) v = Mathf.Min(v, h[k + Nx] + s);
                        if (i < Nx - 1 && j < Nz - 1) v = Mathf.Min(v, h[k + Nx + 1] + t);
                        if (i > 0 && j < Nz - 1) v = Mathf.Min(v, h[k + Nx - 1] + t);
                        h[k] = v;
                    }
            }
        }

        void Smooth(float[] h, int rounds)
        {
            for (int r = 0; r < rounds; r++)
                for (int j = 1; j < Nz - 1; j++)
                    for (int i = 1; i < Nx - 1; i++)
                    {
                        int k = j * Nx + i;
                        if (Away[k] < 3f) continue;
                        h[k] = (h[k] * 2f + h[k - 1] + h[k + 1] + h[k - Nx] + h[k + Nx]) / 6f;
                    }
        }

        // ---- the shape of the country ----

        /// <summary>Height of the route hereabouts, near parts counting most.</summary>
        float PathHeight(float x, float z)
        {
            float sum = 0f, total = 0f;
            foreach (var p in path)
            {
                float dx = p.x - x, dz = p.z - z, d = dx * dx + dz * dz + 40f, w = 1f / (d * d);
                sum += p.y * w; total += w;
            }
            return sum / total;
        }

        public float Noise(float x, float z, float size) => Mathf.PerlinNoise(seedX + x / size, seedZ + z / size) * 2f - 1f;

        static float Ease(float from, float to, float d) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, d));

        /// <summary>Height above the edge of the track at a distance from it.</summary>
        float Profile(float d, float x, float z, float side, bool open)
        {
            // Beside an open edge lies a ditch: grass level with the lane would look like more lane.
            float ditch = open ? -1.15f * (1f - Ease(1.6f, 6f, d)) : -0.25f * (1f - Ease(1.5f, 5f, d));
            float small = Noise(x, z, 7f), mid = Noise(x, z, 24f), broad = Noise(x, z, 75f), pond = 0f;
            if (ponds > 0f)
            {
                float wet = Mathf.InverseLerp(1f - ponds * 1.1f, 1.15f - ponds * 1.1f, Noise(x + 300f, z, 21f) + 0.35f);
                pond = -2.4f * wet * Ease(3.5f, 8f, d) * (1f - Ease(34f, 46f, d));
            }
            float far = Ease(40f, 260f, d);
            switch (Form)
            {
                case LandForm.Flat: return ditch * (open ? 1f : 0.6f) + 0.12f * small * Ease(4f, 10f, d) + 1.2f * mid * Ease(16f, 40f, d) + pond + far * (12f + 14f * broad);
                case LandForm.Rolling: return ditch + Ease(2f, 11f, d) * (0.9f + 0.45f * small) + Ease(8f, 40f, d) * (2.4f + 3.4f * mid) + pond + far * (18f + 26f * broad);
                case LandForm.Steep: return ditch + Ease(2f, 12f, d) * (1.3f + 0.6f * small) + Ease(8f, 45f, d) * (5.5f + 5f * mid) + pond + far * (30f + 45f * broad);
                case LandForm.Dunes:
                {
                    float crest = 1f - Mathf.Abs(Noise(x + z * 0.6f, z * 0.45f, 26f));
                    return ditch + Ease(2f, 12f, d) * (0.5f + 1.1f * crest) + Ease(9f, 40f, d) * (5.5f * crest * crest - 0.8f) + pond + far * (10f + 24f * broad);
                }
                case LandForm.Fen: return ditch - 0.25f + Ease(2f, 9f, d) * (0.5f * small - 0.35f) + Ease(8f, 34f, d) * (0.4f + 1.5f * mid) + far * (6f + 12f * broad);
                case LandForm.Deep: return ditch * 0.4f - 0.7f + 0.5f * small * Ease(2f, 8f, d) + Ease(8f, 40f, d) * (2.2f + 3f * mid) + pond + far * (18f + 22f * broad);
                case LandForm.Cliffs:
                {
                    float wall = Ease(4.5f + 1.6f * small, 9f + 2f * small, d), upper = Ease(13f + 3f * mid, 18f + 3f * mid, d);
                    return ditch + 0.5f * Ease(1f, 4f, d) + wall * (6.5f + 2.2f * mid) + upper * (6f + 4f * mid) + pond + far * (22f + 26f * broad);
                }
                case LandForm.Cave:
                {
                    float wall = Ease(5.5f + 2f * small, 12f + 2.5f * small, d), upper = Ease(15f + 3f * mid, 26f, d);
                    return ditch + 0.35f * small * Ease(1.5f, 4f, d) + wall * (3.6f + 3f * mid) + upper * (13f + 5f * mid) + pond + far * 60f;
                }
                case LandForm.Sea:
                {
                    // Land to the left, open water to the right, with a strip of shore on both.
                    if (side < 0f) return ditch + 0.25f * small * Ease(3f, 8f, d) + Ease(9f, 40f, d) * (2.2f + 2.6f * mid) + pond + far * (14f + 20f * broad);
                    float shore = 5.5f + 4.5f * mid;
                    return ditch - Ease(shore, shore + 7f, d) * 3.8f + 0.2f * small;
                }
                // An island with a shoulder of land round the track, then cliffs down into the sky.
                default: { float brink = 6.5f + 2.2f * small + 2f * mid; return ditch + 0.4f * Ease(2f, 5f, d) - 9f * Ease(brink, brink + 1.8f, d) - 14f * Ease(brink + 1.5f, brink + 6f, d); }
            }
        }

        public float FarHeight(float x, float z)
        {
            float best = float.MaxValue; int near = 0;
            for (int i = 0; i < path.Count; i++)
            {
                float dx = path[i].x - x, dz = path[i].z - z, d = dx * dx + dz * dz;
                if (d < best) { best = d; near = i; }
            }
            Vector3 along = path[Mathf.Min(near + 1, path.Count - 1)] - path[Mathf.Max(near - 1, 0)];
            float side = (x - path[near].x) * along.z - (z - path[near].z) * along.x > 0f ? 1f : -1f;
            return PathHeight(x, z) + Profile(Mathf.Max(0f, Mathf.Sqrt(best) - 9f), x, z, side, false);
        }

        public float FarWater(float x, float z) => Form == LandForm.Sea ? PathHeight(x, z) - 1.35f : NoWater;
    }

    /// <summary>Round claimed spots, quick to ask about.</summary>
    internal sealed class SpotSet
    {
        const float Size = 8f;
        readonly Dictionary<long, List<Vector3>> cells = new Dictionary<long, List<Vector3>>();
        static long Key(int i, int j) => ((long)i << 32) ^ (uint)j;

        public void Add(float x, float z, float r)
        {
            int i0 = Mathf.FloorToInt((x - r) / Size), i1 = Mathf.FloorToInt((x + r) / Size), j0 = Mathf.FloorToInt((z - r) / Size), j1 = Mathf.FloorToInt((z + r) / Size);
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                {
                    if (!cells.TryGetValue(Key(i, j), out var list)) cells[Key(i, j)] = list = new List<Vector3>();
                    list.Add(new Vector3(x, r, z));
                }
        }

        public bool IsFree(float x, float z, float r)
        {
            int i0 = Mathf.FloorToInt((x - r) / Size), i1 = Mathf.FloorToInt((x + r) / Size), j0 = Mathf.FloorToInt((z - r) / Size), j1 = Mathf.FloorToInt((z + r) / Size);
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                {
                    if (!cells.TryGetValue(Key(i, j), out var list)) continue;
                    foreach (var s in list)
                    {
                        float dx = s.x - x, dz = s.z - z, reach = s.y + r;
                        if (dx * dx + dz * dz < reach * reach) return false;
                    }
                }
            return true;
        }
    }
}
