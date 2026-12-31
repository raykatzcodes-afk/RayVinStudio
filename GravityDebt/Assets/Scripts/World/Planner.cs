using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>One attempt at a route: picks pieces, keeps them clear of each other, then adds checkpoints and spots.</summary>
    sealed partial class Planner
    {
        const float MaxHeading = 105f, DeepestRoute = 80f, SeamGradeBlend = 8f;

        readonly System.Random rng;
        readonly int depth;
        readonly BoardTier tier;
        readonly StyleRules rules;
        readonly float t;
        /// <summary>Everyday gaps, and the big hops between islands.</summary>
        readonly TierBudget budget, islandBudget;
        readonly DistrictPlan plan;

        Vector3 cursor;
        float heading, seam, grade, length;
        int section, terraceSide;

        public Planner(System.Random rng, int depth, BoardTier tier, CourseStyle style)
        {
            this.rng = rng; this.depth = depth; this.tier = tier;
            rules = StyleRules.For(style);
            t = LayoutPlanner.Hardness(depth);
            islandBudget = TierBudget.For(tier, depth);
            // Glider drops everywhere would sink the district so far that a fall takes an age to end.
            budget = tier == BoardTier.Glider ? TierBudget.For(BoardTier.Hoverboard, depth) : islandBudget;
            plan = new DistrictPlan { Depth = depth, Tier = tier, Style = style };
        }

        float Range(float a, float b) => a + (b - a) * (float)rng.NextDouble();
        bool Chance(float p) => rng.NextDouble() < p;
        int Side() => rng.Next(2) * 2 - 1;

        public bool TryRun(out DistrictPlan result)
        {
            result = plan;
            plan.Name = DistrictNames.Make(rng);
            StartSection();
            seam = NextSeam();
            if (!Place(rules.Hubs ? Hub(ModuleKind.Spawn) : Start())) return false;

            float cap = LayoutPlanner.MaxRoute(depth), target = cap * Range(0.8f, 0.92f);
            const float exitRoom = 40f;
            int pieces = 0, inSection = 0, sectionSize = 3 + rng.Next(2);
            bool forked = false, gapSeen = false;
            var previous = ModuleKind.Spawn;

            while (length < target - exitRoom)
            {
                float room = cap - exitRoom - length;
                if (inSection >= sectionSize && room > 75f)
                {
                    StartSection();     // first, as the park's way out must fit the next section
                    if (!TryPlace(() => rules.Hubs ? Hub(ModuleKind.Plaza) : Basin(), room)) return false;
                    section++; inSection = 0; sectionSize = 3 + rng.Next(3);
                    previous = ModuleKind.Plaza;
                    continue;
                }

                ModuleKind wanted = ModuleKind.Exit;
                bool terraced = terraceSide != 0;
                if (pieces == 2) wanted = Signature();
                else if (pieces == 3 && !gapSeen) wanted = terraced || !Chance(0.5f) ? ModuleKind.Gap : ModuleKind.Drop;
                else if (length > cap * 0.45f && !forked && !terraced) wanted = ModuleKind.Fork;

                var last = previous;
                bool first = true;
                bool placed = TryPlace(() =>
                {
                    var kind = first && wanted != ModuleKind.Exit ? wanted : Pick(last);
                    first = false;
                    return Make(kind);
                }, room);
                if (!placed)
                {
                    if (length > cap * 0.62f) break;
                    return false;
                }
                previous = plan.Modules[plan.Modules.Count - 1].Kind;
                forked |= previous == ModuleKind.Fork;
                gapSeen |= plan.Modules[plan.Modules.Count - 1].Gaps.Count > 0;
                pieces++; inSection++;
            }

            terraceSide = 0;
            if (!TryPlace(() => rules.Hubs ? Hub(ModuleKind.Exit) : Finish(), cap - length)) return false;
            if (!forked && !plan.Modules.Exists(m => m.Left == EdgeKind.Terrace || m.Right == EdgeKind.Terrace)) return false;

            JoinEdges();
            AddCheckpoints();
            SpotPlanner.Fill(plan, rng);
            return true;
        }

        void StartSection() => terraceSide = Chance(rules.Terraces) ? Side() : 0;

        float NextSeam() => terraceSide != 0 ? LayoutPlanner.LaneHalf : Range(rules.HalfMin, Mathf.Lerp(rules.HalfMin, rules.HalfMax, 0.6f));

        // ---- choosing ----

        /// <summary>The piece that shows off the current board; every district has at least one.</summary>
        ModuleKind Signature()
        {
            switch (tier)
            {
                case BoardTier.Rocketboard: return ModuleKind.Gap;
                case BoardTier.Hoverboard: return Chance(0.5f) ? ModuleKind.Water : ModuleKind.BrokenGround;
                case BoardTier.Glider: return ModuleKind.Islands;
                default: return terraceSide != 0 ? ModuleKind.StairSet : Pick(ModuleKind.Exit);
            }
        }

        static bool SuitsTerrace(ModuleKind kind) => kind == ModuleKind.Street || kind == ModuleKind.Funbox
            || kind == ModuleKind.StairSet || kind == ModuleKind.Gap || kind == ModuleKind.Rooftops || kind == ModuleKind.Water;

        ModuleKind Pick(ModuleKind previous)
        {
            var choices = new List<(ModuleKind kind, float weight)>();
            if (terraceSide != 0)
            {
                choices.Add((ModuleKind.Street, 3f)); choices.Add((ModuleKind.Funbox, 2f));
                choices.Add((ModuleKind.StairSet, 1.5f)); choices.Add((ModuleKind.Rooftops, depth >= 2 ? 1.5f : 0f));
            }
            else choices.AddRange(rules.Kinds);
            choices.Add((ModuleKind.Gap, 0.5f + 1.2f * t + (tier == BoardTier.Rocketboard ? 1.5f : 0f)));
            if (tier == BoardTier.Hoverboard)
            {
                choices.Add((ModuleKind.BrokenGround, terraceSide != 0 ? 0f : 1.6f)); choices.Add((ModuleKind.Water, 1.6f));
            }
            if (tier == BoardTier.Glider && terraceSide == 0) choices.Add((ModuleKind.Islands, 1.5f + t));

            float total = 0f;
            for (int i = 0; i < choices.Count; i++)
            {
                // Once in a row, and less likely again soon after.
                float weight = choices[i].kind == previous ? 0f : choices[i].weight;
                foreach (var m in plan.Modules) if (m.Kind == choices[i].kind) weight *= 0.6f;
                choices[i] = (choices[i].kind, weight);
                total += weight;
            }
            float roll = Range(0f, total);
            foreach (var choice in choices)
            {
                if (choice.weight <= 0f) continue;
                roll -= choice.weight;
                if (roll <= 0f) return choice.kind;
            }
            return choices[0].kind;
        }

        EdgeKind Edge()
        {
            float total = 0f;
            foreach (var e in rules.Edges) total += e.weight;
            float roll = Range(0f, total);
            foreach (var e in rules.Edges)
            {
                roll -= e.weight;
                if (roll <= 0f) return e.kind;
            }
            return rules.Edges[0].kind;
        }

        // ---- placing ----

        bool TryPlace(Func<RouteModule> make, float room)
        {
            for (int i = 0; i < 14; i++)
            {
                var m = make();
                if (m.Length <= room && Place(m)) return true;
            }
            return false;
        }

        bool Place(RouteModule m)
        {
            m.Index = plan.Modules.Count;
            m.Section = section;
            m.Entry = cursor;
            m.Yaw = heading;
            var samples = Samples(m);
            foreach (var a in samples)
            {
                foreach (var b in plan.Track) if (Clash(a, b)) return false;
                foreach (var b in samples) if (Clash(a, b)) return false;
            }
            plan.Track.AddRange(samples);
            plan.Modules.Add(m);
            cursor = m.ExitPoint;
            heading = m.ExitYaw;
            seam = m.ExitHalf;
            length += m.Length;
            grade = m.ExitGrade;
            return true;
        }

        List<TrackSample> Samples(RouteModule m)
        {
            var list = new List<TrackSample>();
            if (m.IsHub)
            {
                list.Add(new TrackSample(m.ToDistrict(new Vector3(0f, 0f, m.HubHalf)), m.ReachAt(0f) * 1.15f, length + m.HubHalf, m.Index));
                return list;
            }
            int n = Mathf.CeilToInt(m.Length / 3f);
            for (int i = 0; i < n; i++)
            {
                float z = m.Length * (i + 0.5f) / n;
                list.Add(new TrackSample(m.ToDistrict(new Vector3(0f, m.HeightAt(z), z)), m.ReachAt(z), length + z, m.Index));
            }
            return list;
        }

        /// <summary>Too close from above without the height to pass over. Neighbours along the way always touch.</summary>
        static bool Clash(TrackSample a, TrackSample b)
        {
            float reach = a.Reach + b.Reach + 1.5f;
            if (Mathf.Abs(a.Along - b.Along) < reach * 1.45f + 6f) return false;
            Vector3 d = a.Position - b.Position;
            return d.x * d.x + d.z * d.z < reach * reach && Mathf.Abs(d.y) < LayoutPlanner.CrossingHeight;
        }

        // ---- finishing ----

        void JoinEdges()
        {
            for (int i = 0; i < plan.Modules.Count; i++)
            {
                var m = plan.Modules[i];
                var before = i > 0 ? plan.Modules[i - 1] : null;
                var after = i + 1 < plan.Modules.Count ? plan.Modules[i + 1] : null;
                m.LeftJoinsBefore = Joins(before, m, x => x.Left); m.LeftJoinsAfter = Joins(m, after, x => x.Left);
                m.RightJoinsBefore = Joins(before, m, x => x.Right); m.RightJoinsAfter = Joins(m, after, x => x.Right);
                m.TerraceStarts = m.Left == EdgeKind.Terrace ? !m.LeftJoinsBefore : !m.RightJoinsBefore;
                m.TerraceEnds = m.Left == EdgeKind.Terrace ? !m.LeftJoinsAfter : !m.RightJoinsAfter;
                if (m.IsHub) continue;
                if (m.Left == EdgeKind.Terrace) AddTerraceCoins(m, -1);
                if (m.Right == EdgeKind.Terrace) AddTerraceCoins(m, 1);
            }
            foreach (var a in plan.Track)
                foreach (var b in plan.Track)
                {
                    float reach = a.Reach + b.Reach + 2f, dx = a.Position.x - b.Position.x, dz = a.Position.z - b.Position.z;
                    float room = a.Position.y - b.Position.y;
                    if (room > LayoutPlanner.CrossingHeight * 0.9f && dx * dx + dz * dz < reach * reach)
                        plan.Modules[a.Module].RoomBelow = Mathf.Min(plan.Modules[a.Module].RoomBelow, room);
                }
        }

        static bool Joins(RouteModule a, RouteModule b, Func<RouteModule, EdgeKind> side) =>
            a != null && b != null && !a.IsHub && !b.IsHub && a.Strips.Count == 1 && b.Strips.Count == 1 && side(a) == side(b);

        void AddTerraceCoins(RouteModule m, int side)
        {
            for (float z = 9f; z < m.Length - 8f; z += 4f)
            {
                bool overGap = false;
                foreach (var gap in m.Gaps) overGap |= z > gap.Start - 0.5f && z < gap.End + 0.5f;
                float x = side * (m.Main.Half.At(z) + LayoutPlanner.TerraceWidth * 0.5f);
                if (!overGap) m.Coins.Add(new Vector3(x, m.Main.Point(z, side).y + m.TerraceRaise(z) + 0.8f, z));
            }
        }

        void AddCheckpoints()
        {
            float since = 0f;
            foreach (var m in plan.Modules)
            {
                bool rest = m.IsPlaza && m.Kind != ModuleKind.Spawn;
                if (rest || since > 10f && m.Gaps.Count > 0 || since > 75f)
                {
                    m.HasCheckpoint = true;
                    m.CheckpointZ = m.IsHub ? 2f : 1f;
                    since = 0f;
                }
                since += m.Length;
            }
        }
    }
}
