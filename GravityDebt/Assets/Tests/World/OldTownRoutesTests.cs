using GravityDebt.Core;
using NUnit.Framework;
using UnityEngine;

namespace GravityDebt.World.Tests
{
    public sealed class OldTownRoutesTests
    {
        const float FullPopNow = 0.96f, FullPopCrisp = 0.72f, StreetSpeed = 13f;

        [Test]
        public void OldTownAlwaysFollowsBellwaterAtDepthTwo()
        {
            foreach (int seed in new[] { 0, 1, 17, 551, 3019 })
            {
                Assert.AreEqual("bellwater-commons", BiomeCatalog.Pick(seed, 1, BoardTier.Skateboard).Id);
                Assert.AreEqual("old-town-heights", BiomeCatalog.Pick(seed, 2, BoardTier.Skateboard).Id);
                Assert.AreEqual("old-town-heights", BiomeCatalog.Pick(seed, 2, BoardTier.Glider).Id);
            }
        }

        [Test]
        public void EveryStreetRoofAndCanalBranchReconnectsToTheExitRoute()
        {
            for (int seed = 0; seed < 32; seed++)
            {
                var plan = LayoutPlanner.Plan(seed * 6151, 2, BoardTier.Skateboard, CourseStyle.City);
                Assert.AreEqual("Old Town Heights", plan.Name);
                Assert.AreEqual(ModuleKind.Spawn, plan.Modules[0].Kind);
                Assert.AreEqual(ModuleKind.Exit, plan.Modules[plan.Modules.Count - 1].Kind);
                int branches = 0;
                foreach (var module in plan.Modules)
                {
                    if (module.Strips.Count < 3) continue;
                    branches++;
                    float street = module.HeightAt(module.Length * 0.5f);
                    Assert.Greater(module.Strips[1].ProfileAt(module.Length * 0.5f), street + 2.8f, $"seed {seed}: roof height");
                    Assert.Less(module.Strips[2].ProfileAt(module.Length * 0.5f), street - 2.2f, $"seed {seed}: canal depth");
                    for (int i = 1; i < module.Strips.Count; i++)
                    {
                        Strip route = module.Strips[i];
                        Assert.AreEqual(0f, route.Centre.At(0f), 0.01f);
                        Assert.AreEqual(0f, route.Centre.At(module.Length), 0.01f);
                        Assert.AreEqual(module.HeightAt(0f), route.ProfileAt(0f), 0.01f);
                        Assert.AreEqual(module.HeightAt(module.Length), route.ProfileAt(module.Length), 0.01f);
                        Assert.IsTrue(route.Covers(0f, 0f));
                        Assert.IsTrue(route.Covers(0f, module.Length));
                    }
                }
                Assert.GreaterOrEqual(branches, 2, $"seed {seed}: expected two separate up-route shortcuts");
            }
        }

        [Test]
        public void AllMainAndRoofGapsFitBothSkaterJumpBenchmarks()
        {
            float minimumRange = Mathf.Min(FullPopNow, FullPopCrisp) * StreetSpeed;
            for (int seed = 0; seed < 32; seed++)
            {
                var plan = LayoutPlanner.Plan(seed * 6151, 2, BoardTier.Skateboard, CourseStyle.City);
                foreach (var module in plan.Modules)
                    foreach (var strip in module.Strips)
                        foreach (var gap in strip.Gaps)
                        {
                            Assert.Less(gap.Length, minimumRange, $"seed {seed}, {module.Kind}, gap {gap.Length:0.00}m exceeds {minimumRange:0.00}m");
                            Assert.GreaterOrEqual(gap.Drop, -0.1f);
                        }
            }
            Assert.Less(OldTownRoutes.RoofGap(FullPopNow, StreetSpeed), minimumRange);
            Assert.Less(OldTownRoutes.RoofGap(FullPopCrisp, StreetSpeed), minimumRange);
        }
    }
}
