using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>
    /// Finds clear, nearly straight stretches of the main way for enemies and boosters. The route is cut into 1 m
    /// slices, each a row of half-metre cells that are free or not; a spot is a corridor free through every slice it spans.
    /// </summary>
    static class SpotPlanner
    {
        public const float SpawnClearance = 26f, ExitClearance = 12f, CheckpointClearance = 8f, BoosterClearance = 9f;
        /// <summary>Nothing stands on the landing after a gap in the main way, nor on the run-up to it.</summary>
        public const float LandingClearance = 11f, RunUpClearance = 4f;
        const int Cells = 64;
        const float CellSize = 0.5f, Headroom = 3.5f, WidestHalf = 6f;

        sealed class Slice
        {
            public RouteModule Module;
            public float Z, Along;
            public ulong Free;          // one bit per cell, from x = -16
            public bool Landing;        // too near a gap for an enemy
            public bool Breaks;         // the way turns off sharply after this slice
            public Vector3 Middle;
        }

        public static void Fill(DistrictPlan plan, System.Random rng)
        {
            var slices = Slices(plan);
            var spawn = plan.Modules[0].ToDistrict(new Vector3(0f, 0f, DistrictGenerator.SpawnZ));
            var exit = plan.Modules[plan.Modules.Count - 1];
            var gate = exit.ToDistrict(new Vector3(0f, 0f, DistrictGenerator.GateZ(exit)));
            var checkpoints = new List<Vector3>();
            foreach (var m in plan.Modules)
                if (m.HasCheckpoint) checkpoints.Add(m.ToDistrict(new Vector3(m.Main.Centre.At(m.CheckpointZ), m.HeightAt(m.CheckpointZ), m.CheckpointZ)));

            float t = LayoutPlanner.Hardness(plan.Depth);
            Boosters(plan, slices, Mathf.RoundToInt(Mathf.Lerp(5f, 10f, t)), spawn, gate, checkpoints);
            Enemies(plan, slices, Mathf.RoundToInt(Mathf.Lerp(15f, 30f, t)), spawn, gate, checkpoints, rng);
        }

        static List<Slice> Slices(DistrictPlan plan)
        {
            var slices = new List<Slice>();
            float along = 0f;
            foreach (var m in plan.Modules)
            {
                for (float z = 0.5f; z < m.Length; z += 1f)
                {
                    var slice = new Slice { Module = m, Z = z, Along = along + z, Middle = m.ToDistrict(new Vector3(0f, m.HeightAt(z), z)) };
                    foreach (var gap in m.Gaps) slice.Landing |= z > gap.Start - RunUpClearance && z < gap.End + LandingClearance;
                    if (!m.Bowl && m.Kind != ModuleKind.Water)
                        for (int c = 0; c < Cells; c++) if (IsFree(m, CellX(c), z)) slice.Free |= 1UL << c;
                    slices.Add(slice);
                }
                slices[slices.Count - 1].Breaks = m.Turn != 0;
                along += m.Length;
            }
            // Landings run on into the next module.
            float until = float.MinValue;
            foreach (var slice in slices)
            {
                foreach (var gap in slice.Module.Gaps) if (slice.Z > gap.End) until = Mathf.Max(until, slice.Along - slice.Z + gap.End + LandingClearance);
                slice.Landing |= slice.Along < until;
            }
            return slices;
        }

        static float CellX(int cell) => (cell - Cells / 2 + 0.5f) * CellSize;

        static bool IsFree(RouteModule m, float x, float z)
        {
            const float body = 0.3f;
            var main = m.Main;
            float half = main.Half.At(z), off = Mathf.Abs(x - main.Centre.At(z));
            if (main.Section == SectionKind.Pipe) half = Mathf.Lerp(half, Strip.PipeFlat(half) + 0.6f, main.Rise(z));
            if (main.Section == SectionKind.Tube) half = Mathf.Lerp(half, half * 0.45f, main.Rise(z));
            if (off > half - body) return false;
            // Beside the way in and out, a plaza has a raised kerb across its corners.
            if (m.IsPlaza && Mathf.Abs(x) > LayoutPlanner.LaneHalf - body && (z < 1.5f || z > m.Length - 1.5f)) return false;
            foreach (var gap in m.Gaps) if (z > gap.Start - gap.Lip * 8f - 1f && z < gap.End + 1f) return false;
            foreach (var f in m.Features)
            {
                if (f.Kind == FeatureKind.SlalomGate || f.Kind == FeatureKind.Pool) continue;
                if (z > f.Z - 1f && z < f.End + 1f && Mathf.Abs(x - f.X) < f.Width * 0.5f + body) return false;
            }
            foreach (var flight in m.Flights)
                if (z > flight.Start - 1.5f && z < flight.End + 1.5f && Mathf.Abs(x) < m.FlightHalf + 1.2f) return false;
            for (int i = 1; i < m.Strips.Count; i++)
            {
                var s = m.Strips[i];
                if (z < s.Start || z > s.End || Mathf.Abs(x - s.Centre.At(z)) > s.Half.At(z) + body) continue;
                if (s.ProfileAt(z) - m.HeightAt(z) < Headroom) return false;
            }
            return true;
        }

        /// <summary>The widest clear corridor starting at a slice, or false.</summary>
        static bool Corridor(List<Slice> slices, int start, int length, float minHalf, float mostTilt, out PlannedSpot spot)
        {
            spot = default;
            if (start + length >= slices.Count) return false;
            ulong free = ulong.MaxValue;
            for (int i = start; i <= start + length && free != 0; i++)
            {
                free &= slices[i].Free;
                if (slices[i].Breaks && i < start + length) return false;
            }
            if (free == 0) return false;

            int best = 0, end = 0, run = 0;
            for (int c = 0; c < Cells; c++)
            {
                run = (free >> c & 1) != 0 ? run + 1 : 0;
                // Between equals, the one nearer the middle.
                if (run > best || run == best && run > 0 && Mathf.Abs(c - run / 2 - Cells / 2) < Mathf.Abs(end - run / 2 - Cells / 2)) { best = run; end = c; }
            }
            float half = best * CellSize * 0.5f;
            if (half < minHalf) return false;
            float x = CellX(end) - half + CellSize * 0.5f;

            Vector3 At(int i) { var s = slices[i]; return s.Module.ToDistrict(new Vector3(x, s.Module.Main.SurfaceAt(x, s.Z), s.Z)); }
            Vector3 foot = At(start), aim = At(start + length / 2) - foot;
            Vector3 level = new Vector3(aim.x, 0f, aim.z).normalized, right = new Vector3(level.z, 0f, -level.x);
            float slope = aim.y / Mathf.Max(0.1f, new Vector2(aim.x, aim.z).magnitude);
            if (Mathf.Abs(slope) > 0.3f) return false;

            // How far the way drifts from a straight, flat board laid along it.
            float drift = 0f;
            for (int i = start + 2; i <= start + length; i += 2)
            {
                Vector3 d = At(i) - foot;
                float ahead = Vector3.Dot(d, level), sideways = Mathf.Abs(Vector3.Dot(d, right));
                bool used = i <= start + length / 2;
                if (used) drift = Mathf.Max(drift, sideways);
                if (sideways > (used ? 1.3f : 6f)) return false;
                if (used && Mathf.Abs(d.y - ahead * slope) > 1f) return false;
            }
            half = Mathf.Min(half - drift, WidestHalf);
            if (half < minHalf) return false;

            var first = slices[start];
            float reach = Mathf.Min(1f, half * 0.5f);
            var strip = first.Module.Main;
            float tilt = (strip.SurfaceAt(x + reach, first.Z) - strip.SurfaceAt(x - reach, first.Z)) / (2f * reach);
            if (Mathf.Abs(tilt) > mostTilt) return false;
            Vector3 forward = (level + Vector3.up * slope).normalized;
            Vector3 up = Vector3.Cross(forward, (right + Vector3.up * tilt).normalized).normalized;
            spot = new PlannedSpot
            {
                Module = first.Module.Index, Along = first.Along, Position = foot, Forward = forward, Up = up,
                HalfWidth = half, Length = length
            };
            return true;
        }

        static bool Near(Vector3 a, Vector3 b, float distance) => (a - b).sqrMagnitude < distance * distance;

        static void Boosters(DistrictPlan plan, List<Slice> slices, int wanted, Vector3 spawn, Vector3 gate, List<Vector3> checkpoints)
        {
            float route = slices[slices.Count - 1].Along, apart = Mathf.Min(30f, route / (wanted + 1f) * 0.7f);
            bool TryAdd(int i, int length, float minHalf)
            {
                if (i < 0 || plan.BoosterSpots.Count >= wanted || !Corridor(slices, i, length, minHalf, 0.2f, out var spot)) return false;
                if (Near(spot.Position, spawn, 16f) || Near(spot.Position, gate, 20f)) return false;
                foreach (var c in checkpoints) if (Near(spot.Position, c, 5f)) return false;
                foreach (var b in plan.BoosterSpots) if (Near(spot.Position, b.Position, apart)) return false;
                plan.BoosterSpots.Add(spot);
                return true;
            }

            // First the run-ups to the bigger holes, then whatever straights are left, evenly.
            int budget = Mathf.Max(2, wanted / 2);
            for (int i = 1; i < slices.Count && plan.BoosterSpots.Count < budget; i++)
            {
                var m = slices[i].Module;
                foreach (var gap in m.Gaps)
                {
                    if (gap.Length < 2.5f || slices[i].Z < gap.Start - gap.Lip * 8f - 2f || slices[i - 1].Z >= gap.Start - gap.Lip * 8f - 2f && slices[i - 1].Module == m) continue;
                    foreach (int length in new[] { 14, 12, 8 })
                        if (TryAdd(i - length - 1, length, 1.8f)) break;
                }
            }
            foreach (float minHalf in new[] { 2.5f, 1.6f })
                for (int k = 0; k < wanted && plan.BoosterSpots.Count < wanted; k++)
                {
                    int from = (int)((k + 0.4f) / wanted * slices.Count), to = Mathf.Min(slices.Count, from + slices.Count / wanted);
                    for (int i = from; i < to; i += 2)
                        if (TryAdd(i, 18, minHalf) || TryAdd(i, 13, minHalf)) break;
                }
            plan.BoosterSpots.Sort((a, b) => a.Along.CompareTo(b.Along));
        }

        static void Enemies(DistrictPlan plan, List<Slice> slices, int wanted, Vector3 spawn, Vector3 gate, List<Vector3> checkpoints, System.Random rng)
        {
            var found = new List<PlannedSpot>();
            for (int i = 0; i < slices.Count; i++)
            {
                var slice = slices[i];
                if (slice.Landing) continue;
                if (Near(slice.Middle, spawn, SpawnClearance) || Near(slice.Middle, gate, ExitClearance)) continue;
                // Roomy if possible; short or narrow places still suit some hazards.
                bool any = false;
                PlannedSpot spot = default;
                foreach (float half in new[] { 2.9f, 1.8f })
                    foreach (int length in new[] { 24, 20, 16, 12, 8 })
                        if (!any && (half < 2f || length >= 16)) any = Corridor(slices, i, length, half, 0.36f, out spot);
                if (!any) continue;
                bool clear = !Near(spot.Position, spawn, SpawnClearance) && !Near(spot.Position, gate, ExitClearance);
                foreach (var c in checkpoints) clear &= !Near(spot.Position, c, CheckpointClearance);
                foreach (var b in plan.BoosterSpots) clear &= !Near(spot.Position, b.Position, BoosterClearance);
                if (clear) found.Add(spot);
            }

            // Walk the route taking the next spot far enough on; tighten the spacing until there are enough.
            float roomy = plan.RouteLength / wanted, tight = 14f + 4f * (int)plan.Tier + 1f;
            float offset = (float)rng.NextDouble() * 6f;
            for (float spacing = Mathf.Max(roomy, tight); ; spacing -= 1f)
            {
                plan.EnemySpots.Clear();
                foreach (var spot in found)
                {
                    if (plan.EnemySpots.Count >= wanted) break;
                    if (spot.Along < SpawnClearance + offset && found.Count > wanted * 3) continue;
                    bool free = true;
                    foreach (var other in plan.EnemySpots) free &= !Near(spot.Position, other.Position, spacing);
                    if (free) plan.EnemySpots.Add(spot);
                }
                if (plan.EnemySpots.Count >= wanted || spacing - 1f < Mathf.Min(tight, roomy)) return;
            }
        }
    }
}
