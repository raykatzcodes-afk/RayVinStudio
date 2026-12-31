using System;
using System.Text;
using GravityDebt.Core;
using NUnit.Framework;
using UnityEngine;

namespace GravityDebt.World.Tests
{
    public sealed class LayoutPlannerTests
    {
        const int Seeds = 60;

        static void ForEachPlan(Action<DistrictPlan, string> check)
        {
            foreach (BoardTier tier in Enum.GetValues(typeof(BoardTier)))
                for (int depth = 1; depth <= 8; depth++)
                    for (int seed = 0; seed < Seeds; seed++)
                        check(LayoutPlanner.Plan(seed * 7919 - 1000, depth, tier), $"{tier} depth {depth} seed {seed * 7919 - 1000}");
        }

        static string Describe(DistrictPlan plan)
        {
            var text = new StringBuilder(plan.Name);
            foreach (var m in plan.Modules)
            {
                text.Append('|').Append(m.Kind).Append(m.Entry.ToString("R")).Append(m.Heading).Append(m.Left).Append(m.Right).Append(m.Length.ToString("R"));
                foreach (var g in m.Gaps) text.Append(g.Start.ToString("R")).Append(',').Append(g.Length.ToString("R"));
                foreach (var f in m.Features) text.Append(f.Kind).Append(f.X.ToString("R")).Append(f.Z.ToString("R"));
                foreach (var c in m.Coins) text.Append(c.ToString("R"));
            }
            foreach (var s in plan.Scenery) text.Append(s.Position.ToString("R"));
            return text.ToString();
        }

        [Test]
        public void SameInputsGiveTheSamePlan()
        {
            for (int seed = -5; seed < 40; seed++)
                Assert.AreEqual(Describe(LayoutPlanner.Plan(seed, 4, BoardTier.Hoverboard)), Describe(LayoutPlanner.Plan(seed, 4, BoardTier.Hoverboard)));
        }

        [Test]
        public void SeedDepthAndTierEachChangeThePlan()
        {
            string plan = Describe(LayoutPlanner.Plan(11, 3, BoardTier.Rocketboard));
            Assert.AreNotEqual(plan, Describe(LayoutPlanner.Plan(12, 3, BoardTier.Rocketboard)));
            Assert.AreNotEqual(plan, Describe(LayoutPlanner.Plan(11, 4, BoardTier.Rocketboard)));
            Assert.AreNotEqual(plan, Describe(LayoutPlanner.Plan(11, 3, BoardTier.Skateboard)));
        }

        [Test]
        public void ExtremeSeedsAndDepthsWork()
        {
            foreach (int seed in new[] { int.MinValue, int.MaxValue, 0, -1 })
                foreach (int depth in new[] { -3, 0, 8, 99 })
                    Assert.Greater(LayoutPlanner.Plan(seed, depth, BoardTier.Glider).Modules.Count, 5);
        }

        [Test]
        public void RouteIsConnectedFromSpawnToExit() => ForEachPlan((plan, where) =>
        {
            Assert.AreEqual(ModuleKind.Spawn, plan.Modules[0].Kind, where);
            Assert.AreEqual(ModuleKind.Exit, plan.Modules[plan.Modules.Count - 1].Kind, where);
            for (int i = 0; i < plan.Modules.Count; i++)
            {
                var m = plan.Modules[i];
                if (i > 0)
                {
                    Assert.Less(Vector3.Distance(plan.Modules[i - 1].ExitPoint, m.Entry), 1e-3f, where);
                    Assert.AreEqual(plan.Modules[i - 1].Heading + plan.Modules[i - 1].Turn, m.Heading, where);
                }
                Assert.LessOrEqual(Mathf.Abs(m.Heading), 1, where);
                Assert.AreEqual(Vector2.zero, m.Decks[0][0], where);
                Assert.AreEqual(m.Length, m.Decks[m.Decks.Count - 1][m.Decks[m.Decks.Count - 1].Length - 1].x, 1e-3f, where);
                Assert.AreEqual(m.Decks.Count - 1, m.Gaps.Count, where);
                for (int g = 0; g < m.Gaps.Count; g++)
                {
                    Vector2[] before = m.Decks[g], after = m.Decks[g + 1];
                    Assert.AreEqual(m.Gaps[g].Length, after[0].x - before[before.Length - 1].x, 1e-3f, where);
                    Assert.AreEqual(m.Gaps[g].Drop + m.Gaps[g].Lip, before[before.Length - 1].y - after[0].y, 1e-3f, where);
                }
            }
        });

        [Test]
        public void GroundNeverDoublesBackOrTurnsIntoAWall() => ForEachPlan((plan, where) =>
        {
            foreach (var m in plan.Modules)
                foreach (var deck in m.Decks)
                    for (int i = 1; i < deck.Length; i++)
                    {
                        float dz = deck[i].x - deck[i - 1].x;
                        if (dz <= 0f || Mathf.Abs(deck[i].y - deck[i - 1].y) > LayoutPlanner.MaxSlope * dz)
                            Assert.Fail($"{where}: {m.Kind} at z {deck[i].x}");
                    }
        });

        [Test]
        public void RequiredGapsSuitTheTier() => ForEachPlan((plan, where) =>
        {
            float limit = TierBudget.HardLimit(plan.Tier);
            // Four fifths of stock top speed, a full pop, no boost; a glider holds up half its weight.
            float speed = BoardStats.Default()[StatId.TopSpeed] * 0.8f, pop = BoardStats.Default()[StatId.PopSpeed];
            float gravity = plan.Tier == BoardTier.Glider ? 9.81f * 0.5f : 9.81f;
            foreach (var m in plan.Modules)
            {
                foreach (var gap in m.Gaps)
                {
                    Assert.LessOrEqual(gap.Length, limit + 1e-3f, where);
                    Assert.Greater(LayoutPlanner.JumpRange(speed, pop, gap.Drop + gap.Lip, gravity), gap.Length + 0.5f, where);
                }
                if (m.Kind == ModuleKind.StairSet) Assert.LessOrEqual(m.StairCount * LayoutPlanner.StepRun, 4.5f, where);
                bool needsHover = m.Kind == ModuleKind.Water || m.Kind == ModuleKind.BrokenGround;
                if (needsHover) Assert.GreaterOrEqual((int)plan.Tier, (int)BoardTier.Hoverboard, where);
                if (m.Kind == ModuleKind.Islands) Assert.AreEqual(BoardTier.Glider, plan.Tier, where);
            }
        });

        [Test]
        public void RouteRunsDownhillAndNeverCrossesItself() => ForEachPlan((plan, where) =>
        {
            Assert.Less(plan.Modules[plan.Modules.Count - 1].Entry.y, plan.Modules[0].Entry.y - 1f, where);
            for (int a = 0; a < plan.Modules.Count; a++)
                for (int b = a + 1; b < plan.Modules.Count; b++)
                {
                    Vector4 p = plan.Modules[a].Footprint(10f), q = plan.Modules[b].Footprint(10f);
                    if (p.x < q.z - 0.01f && q.x < p.z - 0.01f && p.y < q.w - 0.01f && q.y < p.w - 0.01f)
                        Assert.Fail($"{where}: modules {a} and {b} overlap");
                }
        });

        [Test]
        public void DifficultyRisesWithDepth()
        {
            foreach (BoardTier tier in Enum.GetValues(typeof(BoardTier)))
            {
                float early = 0f, late = 0f;
                for (int seed = 0; seed < Seeds; seed++)
                {
                    early += TotalGap(LayoutPlanner.Plan(seed, 1, tier));
                    late += TotalGap(LayoutPlanner.Plan(seed, 8, tier));
                }
                Assert.Greater(late, early * 1.5f, tier.ToString());
            }
        }

        static float TotalGap(DistrictPlan plan)
        {
            float sum = 0f;
            foreach (var m in plan.Modules) foreach (var g in m.Gaps) sum += g.Length;
            return sum;
        }

        [Test]
        public void EveryDistrictOffersASideLineAndCheckpoints() => ForEachPlan((plan, where) =>
        {
            Assert.IsTrue(plan.Modules.Exists(m => m.Left == EdgeKind.Terrace || m.Right == EdgeKind.Terrace), where);
            Assert.GreaterOrEqual(plan.Modules.FindAll(m => m.HasCheckpoint).Count, 4, where);
        });
    }
}
