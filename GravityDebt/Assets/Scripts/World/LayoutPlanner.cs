using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>What a tier can be asked to clear at a given depth.</summary>
    public readonly struct TierBudget
    {
        public readonly float MinGap, MaxGap, MinDrop, MaxDrop, Lip, LipLength;

        TierBudget(float minGap, float maxGap, float minDrop, float maxDrop, float lip, float lipLength)
        { MinGap = minGap; MaxGap = maxGap; MinDrop = minDrop; MaxDrop = maxDrop; Lip = lip; LipLength = lipLength; }

        /// <summary>No required gap is ever longer than this for the tier, at any depth.</summary>
        public static float HardLimit(BoardTier tier)
        {
            switch (tier)
            {
                case BoardTier.Rocketboard: return 9f;
                case BoardTier.Hoverboard: return 8f;
                case BoardTier.Glider: return 24f;
                default: return 4.5f;
            }
        }

        public static TierBudget For(BoardTier tier, int depth)
        {
            float t = LayoutPlanner.Hardness(depth), limit = HardLimit(tier);
            switch (tier)
            {
                case BoardTier.Rocketboard:
                    return new TierBudget(3.5f + t, Mathf.Lerp(6f, limit, t), 0.7f, Mathf.Lerp(1.2f, 2.5f, t), 0.8f, 5f);
                case BoardTier.Hoverboard:
                    return new TierBudget(3f + t, Mathf.Lerp(5f, limit, t), 0.5f, Mathf.Lerp(1.2f, 2f, t), 0.5f, 4f);
                case BoardTier.Glider:
                    return new TierBudget(10f + 3f * t, Mathf.Lerp(16f, limit, t), 5f, Mathf.Lerp(6f, 8f, t), 1.1f, 7f);
                default:
                    return new TierBudget(1.6f + 0.6f * t, Mathf.Lerp(2.6f, limit, t), 0.2f, Mathf.Lerp(0.5f, 1.4f, t), 0.45f, 3.5f);
            }
        }
    }

    /// <summary>
    /// Plans a district from numbers alone: seed, depth and tier in, the same plan out.
    /// The route only ever heads forward, left or right and turns on plazas, so it cannot cross itself.
    /// </summary>
    public static class LayoutPlanner
    {
        public const float LaneHalf = 6f;
        public const float PlazaHalf = 12f;
        public const float PlazaLength = PlazaHalf * 2f;
        public const float StepRun = 0.5f, StepRise = 0.17f;
        public const float TerraceHeight = 0.9f, TerraceRamp = 8f, TerraceInner = 6f, TerraceOuter = 10f;
        public const float MaxSlope = 0.6f;

        /// <summary>0 at depth 1, 1 at depth 8.</summary>
        public static float Hardness(int depth) => Mathf.Clamp01((depth - 1) / 7f);

        /// <summary>Level distance covered by a full pop at a given speed onto ground that is lower by drop.</summary>
        public static float JumpRange(float speed, float popSpeed, float drop, float gravity = 9.81f) =>
            speed * (popSpeed + Mathf.Sqrt(popSpeed * popSpeed + 2f * gravity * Mathf.Max(0f, drop))) / gravity;

        public static int MixSeed(int seed, int depth, BoardTier tier)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)seed) * 16777619u;
                h = (h ^ (uint)depth) * 16777619u;
                h = (h ^ (uint)tier) * 16777619u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                return (int)(h & 0x7fffffff);
            }
        }

        public static DistrictPlan Plan(int seed, int depth, BoardTier tier)
        {
            depth = Mathf.Clamp(depth, 1, 8);
            return new Planner(new System.Random(MixSeed(seed, depth, tier)), depth, tier).Run();
        }

        /// <summary>Lays down one module's ground, front to back.</summary>
        sealed class Ground
        {
            readonly RouteModule module;
            List<Vector2> points = new List<Vector2> { Vector2.zero };
            float z, y, lip;

            public Ground(RouteModule module) { this.module = module; }
            public float Z => z;

            public Ground Flat(float length)
            {
                z += length;
                points.Add(new Vector2(z, y));
                return this;
            }

            /// <summary>A slope that starts and ends level, so there is no crease to catch a wheel.</summary>
            public Ground Ease(float length, float rise)
            {
                int n = Mathf.Max(6, Mathf.CeilToInt(length / 0.8f));
                float z0 = z, y0 = y;
                for (int i = 1; i <= n; i++)
                {
                    float s = i / (float)n;
                    points.Add(new Vector2(z0 + length * s, y0 + rise * s * s * (3f - 2f * s)));
                }
                z = z0 + length; y = y0 + rise;
                return this;
            }

            public Ground Kick(float length, float height)
            {
                const int n = 10;
                float z0 = z, y0 = y;
                for (int i = 1; i <= n; i++)
                {
                    float s = i / (float)n;
                    points.Add(new Vector2(z0 + length * s, y0 + height * s * s));
                }
                z = z0 + length; y = y0 + height; lip = height;
                return this;
            }

            public Ground Break(float gap, float drop)
            {
                module.Gaps.Add(new GapSpan(z, gap, drop, lip));
                module.Decks.Add(points.ToArray());
                z += gap; y -= lip + drop; lip = 0f;
                points = new List<Vector2> { new Vector2(z, y) };
                return this;
            }

            public void Done()
            {
                module.Decks.Add(points.ToArray());
                module.Length = z;
            }
        }

        sealed class Planner
        {
            readonly System.Random rng;
            readonly int depth;
            readonly BoardTier tier;
            readonly float t;
            /// <summary>Everyday gaps, and the big hops between islands.</summary>
            readonly TierBudget budget, islandBudget;
            readonly DistrictPlan plan;
            Vector3 cursor;
            int heading;
            int section;

            public Planner(System.Random rng, int depth, BoardTier tier)
            {
                this.rng = rng; this.depth = depth; this.tier = tier;
                t = Hardness(depth);
                islandBudget = TierBudget.For(tier, depth);
                // Glider drops everywhere would sink the district so far that a fall takes an age to end.
                budget = tier == BoardTier.Glider ? TierBudget.For(BoardTier.Hoverboard, depth) : islandBudget;
                plan = new DistrictPlan { Depth = depth, Tier = tier };
            }

            float Range(float a, float b) => a + (b - a) * (float)rng.NextDouble();
            bool Chance(float p) => rng.NextDouble() < p;
            int Side() => rng.Next(2) * 2 - 1;

            public DistrictPlan Run()
            {
                plan.Name = DistrictNames.Make(rng);
                AddPlaza(ModuleKind.Spawn, 0);

                // A glider's pieces are far longer, so it gets fewer of them.
                int sections = 4 + depth / (tier == BoardTier.Glider ? 4 : 3);
                int terraceParity = rng.Next(2);
                for (section = 0; section < sections; section++)
                {
                    AddSection(section % 2 == terraceParity || Chance(0.3f));
                    if (section == sections - 1) break;
                    int turn = heading != 0 ? (Chance(0.75f) ? -heading : 0) : (Chance(0.7f) ? Side() : 0);
                    AddPlaza(ModuleKind.Plaza, turn);
                }
                AddPlaza(ModuleKind.Exit, 0);
                AddScenery();
                return plan;
            }

            void Place(RouteModule m)
            {
                m.Index = plan.Modules.Count;
                m.Section = section;
                m.Entry = cursor;
                m.Heading = heading;
                plan.Modules.Add(m);
                cursor = m.ExitPoint;
                heading += m.Turn;
            }

            // ---- plazas ----

            void AddPlaza(ModuleKind kind, int turn)
            {
                var m = new RouteModule { Kind = kind, Turn = turn, Left = EdgeKind.Quarter, Right = EdgeKind.Quarter };
                new Ground(m).Flat(PlazaLength).Done();
                if (kind != ModuleKind.Spawn) { m.HasCheckpoint = true; m.CheckpointZ = 2f; }
                if (kind == ModuleKind.Plaza)
                {
                    switch (rng.Next(4))
                    {
                        case 0:
                            m.Bowl = true;
                            for (int i = 0; i < 6; i++)
                            {
                                float a = i * Mathf.PI / 3f;
                                m.Coins.Add(new Vector3(Mathf.Cos(a) * 3f, -0.5f, PlazaHalf + Mathf.Sin(a) * 3f));
                            }
                            break;
                        case 1:
                            m.Features.Add(new Feature(FeatureKind.Funbox, 0f, 6.5f, 11f, 5f, 0.9f));
                            m.Coins.Add(new Vector3(0f, 2.4f, PlazaHalf));
                            break;
                        case 2:
                            m.Features.Add(new Feature(FeatureKind.Ledge, -4f, 8f, 7f, 1f, 0.45f));
                            m.Features.Add(new Feature(FeatureKind.Ledge, 4f, 8f, 7f, 1f, 0.45f));
                            break;
                        default:
                            m.Features.Add(new Feature(FeatureKind.ManualPad, 0f, 9f, 5f, 3f, 0.25f));
                            break;
                    }
                }
                Place(m);
            }

            // ---- sections ----

            void AddSection(bool terrace)
            {
                int count = 3 + rng.Next(2) + (depth >= 5 ? 1 : 0);
                int side = Side();
                var previous = ModuleKind.Plaza;
                bool gapSeen = false, islandsSeen = false;
                int first = plan.Modules.Count;
                for (int i = 0; i < count; i++)
                {
                    ModuleKind kind;
                    if (section == 1 && i == 0) kind = Signature();
                    else if (i == count - 1 && !gapSeen && depth > 1 && previous != ModuleKind.Gap) kind = ModuleKind.Gap;
                    else kind = Pick(previous, terrace, !islandsSeen);
                    previous = kind;
                    islandsSeen |= kind == ModuleKind.Islands;

                    var m = new RouteModule { Kind = kind };
                    Shape(m);
                    gapSeen |= m.Gaps.Count > 0;
                    ChooseEdges(m, terrace ? side : 0);
                    m.TerraceStarts = terrace && i == 0;
                    m.TerraceEnds = terrace && i == count - 1;
                    if (terrace) AddTerraceCoins(m, side);
                    if (m.Gaps.Count > 0) { m.HasCheckpoint = true; m.CheckpointZ = 1f; }
                    Place(m);
                }
                // A plaza checkpoint directly before a gap module already covers it.
                plan.Modules[first].HasCheckpoint = false;
            }

            /// <summary>The piece that shows off the current board; every district has at least one.</summary>
            ModuleKind Signature()
            {
                switch (tier)
                {
                    case BoardTier.Rocketboard: return ModuleKind.Gap;
                    case BoardTier.Hoverboard: return Chance(0.5f) ? ModuleKind.Water : ModuleKind.BrokenGround;
                    case BoardTier.Glider: return ModuleKind.Islands;
                    default: return ModuleKind.StairSet;
                }
            }

            ModuleKind Pick(ModuleKind previous, bool terrace, bool allowIslands)
            {
                var weights = new float[(int)ModuleKind.Exit + 1];
                weights[(int)ModuleKind.Street] = 3f;
                weights[(int)ModuleKind.Funbox] = 2f;
                weights[(int)ModuleKind.StairSet] = tier == BoardTier.Skateboard ? 2f : 1f;
                weights[(int)ModuleKind.HalfPipe] = terrace ? 0f : 1.8f;
                weights[(int)ModuleKind.Gap] = 0.8f + 2f * t + (tier == BoardTier.Rocketboard ? 1.5f : 0f);
                weights[(int)ModuleKind.Rooftops] = depth >= 3 ? 0.8f + 1.2f * t : 0f;
                if (tier == BoardTier.Hoverboard)
                {
                    weights[(int)ModuleKind.BrokenGround] = 2.5f;
                    weights[(int)ModuleKind.Water] = 2.5f;
                }
                if (tier == BoardTier.Glider)
                {
                    weights[(int)ModuleKind.Islands] = allowIslands ? 2f + t : 0f;
                    weights[(int)ModuleKind.BrokenGround] = 0.8f;
                    weights[(int)ModuleKind.Water] = 0.8f;
                }
                weights[(int)previous] = 0f;

                float total = 0f;
                foreach (float w in weights) total += w;
                float roll = (float)rng.NextDouble() * total;
                for (int i = 0; i < weights.Length; i++)
                {
                    if (weights[i] <= 0f) continue;
                    roll -= weights[i];
                    if (roll <= 0f) return (ModuleKind)i;
                }
                return ModuleKind.Street;
            }

            void Shape(RouteModule m)
            {
                var g = new Ground(m);
                switch (m.Kind)
                {
                    case ModuleKind.Funbox:
                    {
                        float length = Range(11f, 14f), height = Range(0.7f, 1f);
                        g.Flat(length + 12f).Ease(8f, -Range(0.3f, 0.6f + 0.5f * t)).Flat(2f).Done();
                        m.Features.Add(new Feature(FeatureKind.Funbox, 0f, 7f, length, 5f, height));
                        for (int i = -1; i <= 1; i++) m.Coins.Add(new Vector3(i, height + 1.4f, 7f + length * 0.5f));
                        break;
                    }
                    case ModuleKind.StairSet:
                    {
                        m.StairCount = 4 + Mathf.FloorToInt(t * 4f) + rng.Next(2);
                        m.StairStart = 11f;
                        float run = m.StairCount * StepRun;
                        g.Flat(10f).Ease(run + 2f, -m.StairCount * StepRise).Flat(11f).Done();
                        for (int i = 0; i < 3; i++)
                            m.Coins.Add(new Vector3(1.6f, 1.5f - i * 0.35f, m.StairStart + run * (0.2f + 0.3f * i)));
                        break;
                    }
                    case ModuleKind.HalfPipe:
                    {
                        float length = Range(30f, 40f);
                        g.Flat(2f).Ease(length - 4f, -length * Range(0.03f, 0.05f + 0.03f * t)).Flat(2f).Done();
                        for (int i = 0; i < 4; i++)
                        {
                            float z = 8f + i * (length - 16f) / 3f;
                            m.Coins.Add(new Vector3((i % 2 * 2 - 1) * 4.6f, m.HeightAt(z) + 1.6f, z));
                        }
                        break;
                    }
                    case ModuleKind.Gap:
                        g.Flat(10f).Kick(budget.LipLength, budget.Lip).Break(NextGap(), NextDrop())
                            .Flat(4f).Ease(10f, -Range(0.5f, 1f + t)).Flat(4f).Done();
                        break;
                    case ModuleKind.Rooftops:
                        g.Flat(12f).Break(NextGap(), NextDrop()).Flat(16f)
                            .Break(NextGap(), NextDrop()).Flat(12f).Done();
                        break;
                    case ModuleKind.BrokenGround:
                    {
                        g.Flat(12f);
                        int slabs = 3 + rng.Next(2) + Mathf.RoundToInt(2f * t);
                        for (int i = 0; i < slabs; i++)
                            g.Break(Range(0.7f, 1.1f + 0.7f * t), Range(-0.08f, 0.2f)).Flat(Range(3.5f, 6f));
                        g.Flat(4f).Done();
                        break;
                    }
                    case ModuleKind.Water:
                    {
                        float open = Range(18f, 26f + 8f * t);
                        g.Flat(3f).Ease(4f, -0.6f).Flat(open).Ease(4f, 0.6f).Flat(3f).Done();
                        m.WaterLevel = -0.3f;
                        for (int i = 0; i < 6; i++)
                        {
                            float s = i / 5f;
                            m.Coins.Add(new Vector3(Mathf.Sin(s * Mathf.PI * 2f) * 3.5f, 0.8f, 7f + open * s));
                        }
                        break;
                    }
                    case ModuleKind.Islands:
                        g.Flat(12f).Kick(islandBudget.LipLength, islandBudget.Lip).Break(NextGap(islandBudget), NextDrop(islandBudget))
                            .Flat(8f).Ease(12f, -1f).Flat(4f).Kick(islandBudget.LipLength, islandBudget.Lip).Break(NextGap(islandBudget), NextDrop(islandBudget))
                            .Flat(10f).Ease(10f, -0.8f).Flat(4f).Done();
                        break;
                    default:
                    {
                        float length = Range(30f, 42f);
                        g.Flat(2f).Ease(length - 4f, -length * Range(0.03f, 0.05f + 0.05f * t)).Flat(2f).Done();
                        AddStreetFeatures(m);
                        break;
                    }
                }
                foreach (var gap in m.Gaps)
                    if (gap.Length > 2.5f) AddArcCoins(m, gap);
            }

            float NextGap(TierBudget b) => Range(b.MinGap, b.MaxGap);
            float NextDrop(TierBudget b) => Range(b.MinDrop, b.MaxDrop);
            float NextGap() => NextGap(budget);
            float NextDrop() => NextDrop(budget);

            /// <summary>One obstacle at a time, so there is always a clear way round.</summary>
            void AddStreetFeatures(RouteModule m)
            {
                float z = Range(5f, 8f);
                while (true)
                {
                    float x = Side() * Range(0.5f, 3f);
                    Feature f;
                    switch (rng.Next(5))
                    {
                        case 0: f = new Feature(FeatureKind.Kicker, x, z, 2.8f, 2.6f, Range(0.4f, 0.55f)); break;
                        case 1: f = new Feature(FeatureKind.ManualPad, x, z, Range(4f, 6f), 2.4f, 0.25f); break;
                        case 2: f = new Feature(FeatureKind.Ledge, x, z, Range(5f, 8f), 0.9f, Range(0.4f, 0.5f)); break;
                        default: f = new Feature(FeatureKind.Rail, x, z, Range(5f, 9f), 0.1f, Range(0.45f, 0.65f)); break;
                    }
                    float end = f.Z + f.Length;
                    if (end > m.Length - 5f) break;
                    m.Features.Add(f);
                    for (int i = 0; i < 3; i++)
                    {
                        float cz = f.Z + f.Length * (0.2f + 0.3f * i);
                        m.Coins.Add(new Vector3(x, m.HeightAt(cz) + f.Height + 0.9f, cz));
                    }
                    z = end + Range(5f, 8f);
                }
            }

            void AddArcCoins(RouteModule m, GapSpan gap)
            {
                float from = m.HeightAt(gap.Start), to = m.HeightAt(gap.End);
                int n = gap.Length > 9f ? 5 : 3;
                for (int i = 0; i < n; i++)
                {
                    float s = (i + 0.5f) / n;
                    m.Coins.Add(new Vector3(0f, Mathf.Lerp(from, to, s) + 0.8f + 3.2f * s * (1f - s), gap.Start + gap.Length * s));
                }
            }

            void AddTerraceCoins(RouteModule m, int side)
            {
                float x = side * (TerraceInner + TerraceOuter) * 0.5f;
                for (float z = 9f; z < m.Length - 8f; z += 6f)
                {
                    bool overGap = false;
                    foreach (var gap in m.Gaps) overGap |= z > gap.Start - 0.5f && z < gap.End + 0.5f;
                    if (!overGap) m.Coins.Add(new Vector3(x, m.HeightAt(z) + m.TerraceRaise(z) + 0.8f, z));
                }
            }

            void ChooseEdges(RouteModule m, int terraceSide)
            {
                m.Left = terraceSide < 0 ? EdgeKind.Terrace : ChooseEdge(m.Kind);
                m.Right = terraceSide > 0 ? EdgeKind.Terrace : ChooseEdge(m.Kind);
            }

            EdgeKind ChooseEdge(ModuleKind kind)
            {
                switch (kind)
                {
                    case ModuleKind.HalfPipe:
                    case ModuleKind.BrokenGround:
                        return EdgeKind.Open;
                    case ModuleKind.Street:
                    case ModuleKind.Funbox:
                        double roll = rng.NextDouble();
                        return roll < 0.35 ? EdgeKind.Bank : roll < 0.7 ? EdgeKind.Quarter : EdgeKind.Curb;
                    default:
                        return EdgeKind.Curb;
                }
            }

            // ---- scenery ----

            void AddScenery()
            {
                int routeCount = plan.Modules.Count;
                for (int i = 0; i < routeCount; i++)
                {
                    var m = plan.Modules[i];
                    for (int n = 0; n < 3; n++)
                    {
                        bool tower = Chance(0.45f);
                        var size = tower
                            ? new Vector3(Range(8f, 14f), Range(25f, 50f), Range(8f, 14f))
                            : new Vector3(Range(3f, 9f), Range(2f, 6f), Range(3f, 9f));
                        float reach = Mathf.Max(size.x, size.z) * 0.5f;
                        var at = m.ToDistrict(new Vector3(Side() * (18f + reach + Range(0f, 24f)),
                            tower ? Range(-6f, 12f) : Range(-10f, 16f), Range(0f, m.Length)));
                        if (IsClear(at, reach)) plan.Scenery.Add(new Scenery(at, size, tower));
                    }
                }
            }

            bool IsClear(Vector3 at, float reach)
            {
                foreach (var m in plan.Modules)
                {
                    var r = m.Footprint(17f);
                    if (at.x > r.x - reach - 5f && at.x < r.z + reach + 5f && at.z > r.y - reach - 5f && at.z < r.w + reach + 5f)
                        return false;
                }
                return true;
            }
        }
    }
}
