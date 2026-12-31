using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GravityDebt.World
{
    /// <summary>
    /// Everything between the track and the horizon that BiomeDecorator's special props leave open: the land itself,
    /// walls and hedges along the edge, rows of houses, woods, arches overhead and litter underfoot. Looks only.
    /// </summary>
    internal sealed class Surroundings
    {
        /// <summary>Nothing over the track hangs lower than this; the rules ask for 3.5.</summary>
        public const float Clear = 5.4f;
        /// <summary>Nothing lying on the track is taller than this.</summary>
        public const float LitterHeight = 0.34f;
        const float LitterRange = 75f, GrowthRange = 330f;

        /// <summary>Houses, walls and arches; trees and bushes; litter. One mesh each per stretch.</summary>
        public readonly Patchwork[] Built, Grown, Strewn;
        /// <summary>Pieces that reach over the track, drawn where they stand.</summary>
        public readonly List<(PropBuilder Shape, int Stretch)> Overhead = new List<(PropBuilder, int)>();

        readonly Biome biome;
        readonly Kit kit;
        readonly Land land;
        readonly DistrictPlan plan;
        readonly System.Random rng;
        readonly float detail;
        readonly Dictionary<string, Stamp[]> stamps = new Dictionary<string, Stamp[]>();

        Surroundings(Biome biome, Land land, int seed, int quality)
        {
            this.biome = biome;
            this.land = land;
            kit = Kits.Of(biome);
            plan = land.Plan;
            rng = new System.Random(LayoutPlanner.MixSeed(seed, plan.Depth, plan.Tier, 77));
            detail = quality <= 0 ? 0.35f : quality == 1 ? 0.6f : 0.84f;
            int n = plan.Modules.Count;
            Built = new Patchwork[n]; Grown = new Patchwork[n]; Strewn = new Patchwork[n];
            for (int i = 0; i < n; i++) { Built[i] = new Patchwork(); Grown[i] = new Patchwork(); Strewn[i] = new Patchwork(); }
        }

        float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
        bool Chance(float p) => rng.NextDouble() < p;
        T Pick<T>(IReadOnlyList<T> list) => list[rng.Next(list.Count)];

        /// <summary>Decides where everything goes, without making any Unity objects.</summary>
        public static Surroundings Plan(Biome biome, Land land, int seed, int quality)
        {
            var s = new Surroundings(biome, land, seed, quality);
            s.SpanTheTrack();
            foreach (var line in land.Lines) s.Settle(line);
            foreach (var line in land.Lines) s.LineEdge(line);
            foreach (var line in land.Lines) s.Plant(line);
            foreach (var line in land.Lines) s.Strew(line);
            foreach (var m in plan(land)) s.StrewTrack(m);
            return s;
            List<RouteModule> plan(Land l) => l.Plan.Modules;
        }

        // ---- stamps ----

        /// <summary>One of a few versions of a piece. Least above 0 leaves out details smaller than that, for things further back.</summary>
        Stamp Take(string name, int variants = 4, float least = 0f)
        {
            string key = least > 0f ? name + least : name;
            if (!stamps.TryGetValue(key, out var set))
            {
                stamps[key] = set = new Stamp[variants];
                var part = SceneParts.Find(name);
                for (int i = 0; i < variants; i++)
                {
                    var k = new PropBuilder(rng);
                    part.Draw(k);
                    set[i] = least > 0f ? k.ToStamp(biome).Coarse(least) : k.ToStamp(biome);
                }
            }
            return Pick(set);
        }

        /// <summary>Whether any of a piece would stand in the riders' way.</summary>
        bool Blocks(Stamp stamp, Vector3 at, Quaternion turn, Vector3 scale)
        {
            // Not every corner: neighbours share most of them.
            int step = stamp.Points.Length > 1500 ? 2 : 1;
            for (int i = 0; i < stamp.Points.Length; i += step)
                if (land.InTheWay(at + turn * Vector3.Scale(stamp.Points[i], scale))) return true;
            return false;
        }

        static Quaternion Facing(Vector3 d) => Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);

        // ---- over the track ----

        void SpanTheTrack()
        {
            if (kit.Overs.Length == 0) return;
            float since = 30f;
            string last = null;
            foreach (var m in plan.Modules)
            {
                bool busy = m.IsHub || m.Strips.Count > 1 || m.Main.Section != SectionKind.Flat || m.Kind == ModuleKind.Spiral || m.Kind == ModuleKind.RampLoop
                    || m.Kind == ModuleKind.BigKicker || m.Kind == ModuleKind.BillboardRun || m.Index == 0;
                if (busy) { since += m.Length; continue; }
                for (float z = 7f; z < m.Length - 5f; z += 3f)
                {
                    since += 3f;
                    if (since < 38f || !Spannable(m, z, out float reach, out float left, out float right)) continue;
                    string name = Pick(kit.Overs);
                    if (name == last) name = Pick(kit.Overs);
                    // Heavy masonry only where the span is believable.
                    if (reach > 13f && (name == "gatehouse" || name == "stonearch" || name == "beamgate" || name == "footbridge" || name == "gantry" || name == "pipespan"))
                    {
                        if (reach > 17f) name = kit.Overs[kit.Overs.Length - 1];
                        if (reach > 17f && name != "bunting" && name != "lanterns" && name != "laundry" && name != "boughs" && name != "vines" && name != "rockspan" && name != "rootspan") continue;
                    }
                    var k = new PropBuilder(rng);
                    Vector3 at = m.ToDistrict(new Vector3(0f, m.HeightAt(z), z));
                    k.At(at.x, at.y, at.z, m.Yaw + m.HeadingAt(z), 1f, () => SceneParts.BuildOver(k, name, reach, Clear + 0.35f, left, right));
                    Overhead.Add((k, m.Index));
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Vector3 foot = m.ToDistrict(new Vector3(s * (reach + 1.4f), 0f, z));
                        land.Take(foot.x, foot.z, 2f);
                    }
                    last = name;
                    since = -R(0f, 22f);
                }
            }
        }

        bool Spannable(RouteModule m, float z, out float reach, out float left, out float right)
        {
            left = right = 0f;
            reach = m.ReachAt(z) + 0.5f;
            // Ramps beside the lane stand higher, so their feet do too; the reach already covers them.
            foreach (var gap in m.Gaps) if (z > gap.Start - 9f && z < gap.End + 6f) return false;
            foreach (var f in m.Features) if ((f.Kind == FeatureKind.Kicker || f.Kind == FeatureKind.Billboard) && z > f.Z - 2f && z < f.End + 16f) return false;
            float y = m.HeightAt(z), high = y;
            for (float u = -1f; u <= 1f; u += 0.25f) high = Mathf.Max(high, m.Main.Point(z, u).y);
            for (float d = -3f; d <= 3f; d += 1.5f) high = Mathf.Max(high, m.Main.Point(Mathf.Clamp(z + d, m.Main.Start, m.Main.End), 0f).y);
            if (high - y > 1.3f) return false;
            Vector3 middle = m.ToDistrict(new Vector3(0f, y, z)), a = m.ToDistrict(new Vector3(-reach - 1.4f, 0f, z)), b = m.ToDistrict(new Vector3(reach + 1.4f, 0f, z));
            if (land.ToDeck(a.x, a.z) < 0.7f || land.ToDeck(b.x, b.z) < 0.7f) return false;
            foreach (var s in plan.Track)
            {
                if (Mathf.Abs(s.Module - m.Index) < 2 && Mathf.Abs(s.Position.y - middle.y) < 5f) continue;
                float dx = s.Position.x - middle.x, dz = s.Position.z - middle.z, near = s.Reach + reach + 4f;
                if (dx * dx + dz * dz < near * near) return false;
            }
            left = land.HeightAt(a.x, a.z) - y; right = land.HeightAt(b.x, b.z) - y;
            return left > -9f && right > -9f && left < 4f && right < 4f;
        }

        // ---- houses ----

        static float LengthOf(List<BorderPoint> line)
        {
            float sum = 0f;
            for (int i = 1; i < line.Count; i++) sum += Level(line[i].Position - line[i - 1].Position);
            return sum;
        }

        static float Level(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);

        /// <summary>The border at a distance along it.</summary>
        static BorderPoint Along(List<BorderPoint> line, float s)
        {
            for (int i = 1; i < line.Count; i++)
            {
                float step = Level(line[i].Position - line[i - 1].Position);
                if (s > step && i < line.Count - 1) { s -= step; continue; }
                float t = step > 0f ? Mathf.Clamp01(s / step) : 0f;
                var p = line[i - 1];
                p.Position = Vector3.Lerp(p.Position, line[i].Position, t);
                p.Outward = Vector3.Slerp(p.Outward, line[i].Outward, t);
                p.Along = Vector3.Slerp(p.Along, line[i].Along, t);
                return p;
            }
            return line[0];
        }

        void Settle(List<BorderPoint> line)
        {
            if (kit.Built <= 0f || kit.Rows.Length == 0) return;
            float length = LengthOf(line), s = R(0f, 3f);
            while (s < length - 1f)
            {
                float streak = s + (kit.Built > 0.8f ? R(24f, 60f) : R(9f, 26f));
                while (s < streak && s < length - 1f)
                {
                    float placed = House(line, s, length, 0f);
                    s += placed > 0f ? placed + R(0f, 0.7f) : 1.5f;
                }
                s += Mathf.Lerp(46f, 2.5f, Mathf.Pow(kit.Built, 0.6f)) * R(0.6f, 1.3f);
            }
            // A second row looks over the roofs of the first.
            if (kit.Built < 0.35f) return;
            for (s = R(0f, 6f); s < length; s += R(6.5f, 9f) / Mathf.Lerp(0.6f, 1f, kit.Built) / Mathf.Lerp(0.7f, 1f, detail)) House(line, s, length, 7.4f + R(0f, 3f));
            if (kit.Built > 0.7f && detail > 0.5f) for (s = R(0f, 6f); s < length; s += R(9f, 14f)) House(line, s, length, 16f + R(0f, 6f));
        }

        /// <summary>Puts one house beside the border if there is room. Returns the frontage used, 0 if none.</summary>
        float House(List<BorderPoint> line, float s, float length, float back)
        {
            var part = SceneParts.Find(Pick(kit.Rows));
            float scale = R(0.94f, 1.1f) * (back > 0f ? 1.12f : 1f), w = part.Width * scale, d = part.Depth * scale;
            if (s + w > length + 1.5f && back == 0f) return 0f;
            var p = Along(line, s + w * 0.5f);
            if (p.Kind == EdgeKind.Wall && back == 0f) return 0f;
            Vector3 centre = p.Position + p.Outward * (d * 0.5f + 1.35f + (back > 0f ? back : R(0f, 0.7f)));
            Quaternion turn = Facing(-p.Outward) * Quaternion.Euler(0f, R(-4f, 4f), 0f);
            Vector3 x = turn * Vector3.right * (w * 0.5f), z = turn * Vector3.forward * (d * 0.5f);
            float low = float.MaxValue, high = float.MinValue, front = 0f; bool wet = false;
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                {
                    Vector3 q = centre + x * i + z * j, eaves = q + (x * i + z * j).normalized * 0.7f;
                    if (!land.Holds(q.x, q.z) || land.ToDeck(eaves.x, eaves.z) < 0.05f) return 0f;
                    float h = land.HeightAt(q.x, q.z);
                    low = Mathf.Min(low, h); high = Mathf.Max(high, h);
                    if (j == 1) front += h / 3f;
                    wet |= land.IsWet(q.x, q.z);
                }
            bool stands = part.Name == "stilted" || part.Name == "boathouse";
            if (wet && !stands) return 0f;
            if (high - low > (stands ? 3.6f : 2.8f)) return 0f;
            if (land.Floats && low < p.Position.y - 2.5f) return 0f;
            // Two circles cover an oblong plot.
            float r = d * 0.42f, off = Mathf.Max(0f, w * 0.5f - r) / (w * 0.5f);
            Vector3 a = centre + x * off, b = centre - x * off;
            if (!land.IsFree(a.x, a.z, r) || !land.IsFree(b.x, b.z, r)) return 0f;
            // Plinths go down a metre, so stand as high as that allows.
            centre.y = wet ? Mathf.Max(low, land.WaterAt(centre.x, centre.z) + 0.25f) : Mathf.Min(low + 0.85f * scale, Mathf.Max(front, low));
            var house = Take(part.Name, 4, back > 12f ? 0.12f : back > 0f ? 0.05f : 0.004f);
            var size = new Vector3(scale, scale * R(0.96f, 1.08f), scale);
            if (Blocks(house, centre, turn, size)) return 0f;
            land.Take(a.x, a.z, r); land.Take(b.x, b.z, r);
            Built[p.Module].Add(house, centre, turn, size, rng.Next(-1, 2));
            // Barrels, crates and bushes by the door.
            if (back == 0f && kit.Under.Length > 0)
                for (int i = 0; i < 2; i++)
                {
                    Vector3 q = centre + x * (i == 0 ? -0.8f : 0.8f) + z * 1.12f;
                    Place(Grown[p.Module], Pick(kit.Under), q, R(0.55f, 0.8f), 1.1f, false);
                }
            return w;
        }

        // ---- the edge ----

        void LineEdge(List<BorderPoint> line)
        {
            float length = LengthOf(line), s = 0.2f;
            string kind = Pick(kit.Edges); int left = rng.Next(3, 9);
            const float piece = 2.4f;
            while (s + piece < length + 0.4f)
            {
                if (left-- <= 0) { kind = Pick(kit.Edges); left = rng.Next(3, 9); if (Chance(0.45f)) s += R(0.6f, 2.2f); }
                var a = Along(line, s); var b = Along(line, s + piece);
                var middle = Along(line, s + piece * 0.5f);
                s += piece;
                if (middle.Kind == EdgeKind.Wall && !Chance(0.5f)) continue;
                var part = SceneParts.Find(kind);
                Vector3 out_ = middle.Outward * (0.35f + part.Depth * 0.5f);
                Vector3 pa = a.Position + out_, pb = b.Position + out_, at = (pa + pb) * 0.5f, along = pb - pa;
                // The near face stands a hand's width off its own edge; anything closer belongs to another piece of track.
                Vector3 deep = middle.Outward * (part.Depth * 0.5f);
                bool clear = true;
                foreach (var q in new[] { pa, pb, at })
                    clear &= land.ToDeck(q.x, q.z) > -0.3f + part.Depth * 0.3f && land.ToDeck(q.x - deep.x, q.z - deep.z) > -0.28f && land.ToDeck(q.x + deep.x, q.z + deep.z) > part.Depth * 0.5f - 0.3f;
                if (!clear) continue;
                float ya = land.HeightAt(pa.x, pa.z), yb = land.HeightAt(pb.x, pb.z);
                // Beside a drop the piece hangs on to the edge of the track and not to the ditch below.
                float rail = middle.Position.y - 0.55f;
                ya = Mathf.Max(ya, rail + a.Position.y - middle.Position.y); yb = Mathf.Max(yb, rail + b.Position.y - middle.Position.y);
                if (middle.Position.y - 0.55f > land.HeightAt(at.x, at.z) + 0.7f && !Hangs(kind)) { ya = land.HeightAt(pa.x, pa.z); yb = land.HeightAt(pb.x, pb.z); }
                if (land.HeightAt(at.x, at.z) < middle.Position.y - 2.4f && !Hangs(kind)) continue;
                if (!land.IsFree(at.x, at.z, 0.35f)) continue;
                along.y = yb - ya; at.y = (ya + yb) * 0.5f;
                float reach = Level(along);
                if (reach < 0.8f || Mathf.Abs(along.y) > reach) continue;
                // Local X runs along the edge and Z looks at the track.
                Vector3 toward = -middle.Outward;
                Quaternion turn = Quaternion.LookRotation(toward, Vector3.up);
                float tilt = Mathf.Atan2(along.y, reach) * Mathf.Rad2Deg * (Vector3.Dot(turn * Vector3.right, along) > 0f ? 1f : -1f);
                turn = turn * Quaternion.Euler(0f, 0f, tilt);
                var stretch = new Vector3(reach / piece * 1.02f, R(0.92f, 1.08f), 1f);
                var run = Take(kind, 4);
                if (Blocks(run, at, turn, stretch)) continue;
                Built[middle.Module].Add(run, at, turn, stretch, rng.Next(-1, 2));
                land.Take(at.x, at.z, 0.5f);
            }
        }

        /// <summary>Railings that make sense standing out over water or a drop.</summary>
        static bool Hangs(string kind) => kind == "roperail" || kind == "bollards" || kind == "neonrail" || kind == "pipework";

        // ---- growth ----

        bool Place(Patchwork into, string name, Vector3 at, float scale, float claim, bool wade, float hug = 0.8f, float least = 0f)
        {
            var part = SceneParts.Find(name);
            float r = part.Width * 0.5f * scale;
            if (!land.Holds(at.x, at.z) || land.ToDeck(at.x, at.z) < r * hug + 0.15f) return false;
            bool wet = land.IsWet(at.x, at.z);
            if (wet && !wade) return false;
            if (claim > 0f && !land.Claim(at.x, at.z, r * claim)) return false;
            float e = r * 0.45f, y = land.HeightAt(at.x, at.z);
            float low = Mathf.Min(y, Mathf.Min(Mathf.Min(land.HeightAt(at.x + e, at.z), land.HeightAt(at.x - e, at.z)), Mathf.Min(land.HeightAt(at.x, at.z + e), land.HeightAt(at.x, at.z - e))) + 0.25f);
            if (y - low > 1.6f * Mathf.Max(1f, r)) return false;
            if (wet) low = Mathf.Max(low, land.WaterAt(at.x, at.z) - (name == "boat" ? 0.25f : 0.1f));
            into.Add(Take(name, 4, least), new Vector3(at.x, low - 0.05f, at.z), Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(scale, scale * R(0.88f, 1.15f), scale), rng.Next(-1, 2));
            return true;
        }

        static bool Wades(string name)
        {
            switch (name)
            {
                case "boat": case "pads": case "pilings": case "reeds": case "stiltroot": case "coralfan": case "coraltubes": case "iceblock": case "weeper": case "icespire": case "saltmound": case "terracepool": return true;
                default: return false;
            }
        }

        void Plant(List<BorderPoint> line)
        {
            float length = LengthOf(line), woods = kit.Woods * detail;
            if (length < 3f) return;
            // Bands outwards: how far, how much bigger, and metres of border per tree.
            var bands = new[] { new Vector4(0.6f, 3.2f, 0.92f, 4.6f), new Vector4(4f, 9f, 1.1f, 4.2f), new Vector4(9f, 17f, 1.3f, 3.8f), new Vector4(17f, 28f, 1.5f, 5.2f), new Vector4(28f, 43f, 1.8f, 7f) };
            foreach (var band in bands)
                for (float s = R(0f, 3f); s < length && kit.Trees.Length > 0; s += band.w / Mathf.Max(0.15f, woods) * R(0.6f, 1.4f))
                {
                    var p = Along(line, s);
                    // Earlier names are commoner.
                    string name = kit.Trees[Mathf.Min(rng.Next(kit.Trees.Length), rng.Next(kit.Trees.Length))];
                    float scale = band.z * R(0.8f, 1.2f), r = SceneParts.Find(name).Width * 0.5f * scale;
                    if (land.Floats && band.x > 4f) continue;
                    Vector3 at = p.Position + p.Outward * (r * 0.85f + R(band.x, band.y)) + p.Along * R(-1f, 1f);
                    if (land.Floats && land.HeightAt(at.x, at.z) < p.Position.y - 1.6f) continue;
                    Place(Grown[p.Module], name, at, scale, 0.55f, Wades(name), 0.85f, band.x > 16f ? 0.09f : band.x > 3f ? 0.02f : 0f);
                }
            if (kit.Under.Length == 0) return;
            for (float s = R(0f, 2f); s < length; s += R(1.1f, 2.6f) / detail)
            {
                var p = Along(line, s);
                string name = kit.Under[Mathf.Min(rng.Next(kit.Under.Length), rng.Next(kit.Under.Length))];
                float scale = R(0.6f, 1.15f), r = SceneParts.Find(name).Width * 0.5f * scale, far = R(0f, 1f);
                Vector3 at = p.Position + p.Outward * (r + 0.9f + far * far * 15f);
                if (land.Floats && land.HeightAt(at.x, at.z) < p.Position.y - 1.6f) continue;
                Place(Grown[p.Module], name, at, scale, 0.7f, Wades(name));
            }
        }

        // ---- litter ----

        void Strew(List<BorderPoint> line)
        {
            float length = LengthOf(line);
            if (kit.Litter.Length == 0) return;
            for (float s = 0f, step; s < length; s += step / detail)
            {
                var stamp = Take(Pick(kit.Litter), 6);
                step = 0.5f * Mathf.Max(1f, stamp.Triangles / 38f);
                var p = Along(line, s);
                float t = R(0f, 1f), off = 0.35f + t * t * 13f;
                Vector3 at = p.Position + p.Outward * off + p.Along * R(-0.3f, 0.3f);
                if (!land.Holds(at.x, at.z) || land.ToDeck(at.x, at.z) < 0.1f || land.IsWet(at.x, at.z)) continue;
                float y = land.HeightAt(at.x, at.z);
                if (land.Floats && y < p.Position.y - 2f) continue;
                Strewn[p.Module].Add(stamp, new Vector3(at.x, y, at.z), Lie(at.x, at.z), Vector3.one * R(0.9f, 1.9f), rng.Next(-1, 2));
            }
        }

        Quaternion Lie(float x, float z)
        {
            var n = new Vector3(land.HeightAt(x - 0.6f, z) - land.HeightAt(x + 0.6f, z), 1.2f, land.HeightAt(x, z - 0.6f) - land.HeightAt(x, z + 0.6f));
            return Quaternion.FromToRotation(Vector3.up, n.normalized) * Quaternion.Euler(0f, R(0f, 360f), 0f);
        }

        /// <summary>Low, thin litter on the track: thick at the edges, almost none where people ride.</summary>
        void StrewTrack(RouteModule m)
        {
            if (kit.Litter.Length == 0 || m.Kind == ModuleKind.Water || m.Kind == ModuleKind.GlassPipe) return;
            float density = m.Look == Look.Earth ? 0.34f : m.Look == Look.Stone || m.Look == Look.Paved ? 0.22f : m.Look == Look.Timber ? 0.14f : 0.06f;
            if (m.IsHub)
            {
                if (m.Bowl) return;
                float half = m.HubHalf - 0.4f;
                for (int i = 0; i < 46 * detail; i++)
                {
                    float a = R(-1f, 1f), b = R(-1f, 1f);
                    if (Mathf.Max(Mathf.Abs(a), Mathf.Abs(b)) < 0.72f && !Chance(0.12f)) continue;
                    Drop(m, a * half, m.HubHalf + b * half, 0f, 1f);
                }
                return;
            }
            var strip = m.Main;
            if (strip.Section != SectionKind.Flat) return;
            for (float z = 1f; z < m.Length - 1f; z += 1f)
            {
                float half = strip.Half.At(z);
                int tries = Mathf.CeilToInt(half * 2f * density * detail * 2f);
                for (int i = 0; i < tries; i++)
                {
                    float u = R(-1f, 1f), at = z + R(0f, 1f), x = strip.Centre.At(at) + u * (half - 0.2f);
                    // Thin down the middle, thick towards the edges,
                    // and gathered in drifts, so it looks blown there.
                    float drift = Mathf.PerlinNoise(x * 0.23f + m.Index * 11f, at * 0.17f);
                    if (!Chance(Mathf.Lerp(0.28f, 1f, Mathf.InverseLerp(0.3f, 0.9f, Mathf.Abs(u))) * Mathf.InverseLerp(0.3f, 0.6f, drift))) continue;
                    if (at > strip.End || !strip.Covers(x, at) || !strip.Covers(x, Mathf.Min(at + 0.8f, m.Length)) || !strip.Covers(x, Mathf.Max(0f, at - 0.8f))) continue;
                    Drop(m, x, at, m.SurfaceAt(x, at), Mathf.Abs(u));
                }
            }
        }

        void Drop(RouteModule m, float x, float z, float y, float edge)
        {
            if (float.IsNaN(y)) return;
            foreach (var f in m.Features) if (Mathf.Abs(x - f.X) < f.Width * 0.5f + 0.7f && z > f.Z - 1.2f && z < f.End + 1.2f) return;
            foreach (var f in m.Flights) if (Mathf.Abs(x) < m.FlightHalf + 0.8f && z > f.Start - 1.5f && z < f.End + 1.5f) return;
            foreach (var c in m.Coins) if ((c.x - x) * (c.x - x) + (c.z - z) * (c.z - z) < 1.2f) return;
            Vector3 at = m.ToDistrict(new Vector3(x, y, z));
            foreach (var s in plan.EnemySpots) if (s.Module == m.Index && (s.Position - at).sqrMagnitude < 5f) return;
            foreach (var s in plan.BoosterSpots) if (s.Module == m.Index && (s.Position - at).sqrMagnitude < 9f) return;
            string name = Pick(kit.Litter);
            if (name == "longgrass" || name == "stones") name = edge > 0.85f && name == "longgrass" ? "grass" : kit.Litter[kit.Litter.Length - 1];
            if (name == "stones" || name == "longgrass") return;
            var turn = Quaternion.Euler(0f, R(0f, 360f), 0f);
            if (!m.IsHub)
            {
                float a = m.SurfaceAt(x - 0.3f, z), b = m.SurfaceAt(x + 0.3f, z), c = m.SurfaceAt(x, z - 0.3f), d = m.SurfaceAt(x, z + 0.3f);
                Vector3 across = m.ToDistrict(new Vector3(x + 0.3f, b, z)) - m.ToDistrict(new Vector3(x - 0.3f, a, z)), ahead = m.ToDistrict(new Vector3(x, d, z + 0.3f)) - m.ToDistrict(new Vector3(x, c, z - 0.3f));
                Vector3 n = Vector3.Cross(ahead, across);
                if (float.IsNaN(n.x) || n.y <= 0f) return;
                turn = Quaternion.FromToRotation(Vector3.up, n.normalized) * turn;
            }
            var stamp = Take(name, 6);
            float tall = 0.05f;
            foreach (var p in stamp.Points) tall = Mathf.Max(tall, p.y);
            float scale = Mathf.Min(R(0.8f, 1.3f), (edge > 0.7f ? LitterHeight : 0.16f) / tall);
            Strewn[m.Index].Add(stamp, at, turn, Vector3.one * scale, rng.Next(-1, 2));
        }

        // ---- output ----

        public static void Build(Biome biome, Land land, int seed, int quality, Transform parent, GeneratedMeshes meshes)
        {
            var kit = Kits.Of(biome);
            var scene = Plan(biome, land, seed, quality);
            var root = new GameObject("Surroundings - " + biome.Name).transform;
            root.SetParent(parent, false);
            var culler = root.gameObject.AddComponent<SceneryCuller>();
            // Holds a share in the biome's prop material and gives it back with the district.
            var share = root.gameObject.AddComponent<BiomeMotion>();
            var material = BiomeDecorator.Take(biome);
            share.Hold(biome.Id);

            MeshRenderer Show(string name, Mesh mesh, Material look, bool shadows)
            {
                var piece = new GameObject(name).transform;
                piece.SetParent(root, false);
                piece.gameObject.AddComponent<MeshFilter>().sharedMesh = meshes.Own(mesh);
                var renderer = piece.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = look;
                renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                return renderer;
            }

            float range = quality <= 0 ? 0.5f : quality == 1 ? 0.75f : 1f;
            for (int i = 0; i < scene.Built.Length; i++)
            {
                if (!scene.Built[i].IsEmpty) culler.Watch(Show("Built " + i, scene.Built[i].ToMesh("Built " + i), material, true), GrowthRange * range);
                if (!scene.Grown[i].IsEmpty) culler.Watch(Show("Grown " + i, scene.Grown[i].ToMesh("Grown " + i), material, true), GrowthRange * range);
                if (!scene.Strewn[i].IsEmpty) culler.Watch(Show("Strewn " + i, scene.Strewn[i].ToMesh("Strewn " + i), material, false), LitterRange * range);
            }
            foreach (var (shape, stretch) in scene.Overhead) Show("Over " + stretch, shape.ToMesh("Over " + stretch, biome), material, true);

            var ground = Palette.LandFor(biome, false);
            var water = Palette.LandFor(biome, true);
            new LandMesh(biome, land, kit).Draw((name, mesh, wet, shadows) => Show(name, mesh, wet ? water : ground, shadows));
        }
    }
}
