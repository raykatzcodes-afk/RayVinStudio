using GravityDebt.Core;
using NUnit.Framework;
using UnityEngine;

namespace GravityDebt.World.Tests
{
    public sealed class OldTownRoutesTests
    {
        const float FullPopNow = OldTownRoutes.CurrentAirTime, CurrentPushSpeed = OldTownRoutes.CurrentPushSpeed;
        const float RealisticOllie = OldTownRoutes.BaseAirTime, RealisticPushSpeed = OldTownRoutes.BasePushSpeed;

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
                    if (!module.HasOldTownBranches) continue;
                    Assert.AreEqual(3, module.Strips.Count, $"seed {seed}: Old Town branch module should have a street, roof, and canal");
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
                        foreach (Vector2[] deck in route.Decks)
                            for (int point = 1; point < deck.Length; point++)
                            {
                                float slope = Mathf.Abs(deck[point].y - deck[point - 1].y) / (deck[point].x - deck[point - 1].x);
                                Assert.LessOrEqual(slope, LayoutPlanner.MaxSlope + 0.01f, $"seed {seed}: transfer ramp slope");
                            }
                    }
                }
                Assert.GreaterOrEqual(branches, 2, $"seed {seed}: expected two separate up-route shortcuts");
            }
        }

        [Test]
        public void AllMainAndRoofGapsFitBothSkaterJumpBenchmarks()
        {
            const float popSpeed = 4.6f, popScale = 1.1f, gravityScale = 1f, fallGravity = 1.35f, gravity = 9.81f;
            float launch = popSpeed * popScale;
            float currentAirTime = launch / (gravity * gravityScale) + launch / (gravity * gravityScale * Mathf.Sqrt(fallGravity));
            float currentHeight = launch * launch / (2f * gravity * gravityScale);
            float baseRange = OldTownRoutes.FlatJumpRange(RealisticOllie, RealisticPushSpeed);
            float currentRange = OldTownRoutes.FlatJumpRange(FullPopNow, CurrentPushSpeed);
            float minimumRange = Mathf.Min(baseRange, currentRange);
            float safeStreetGap = OldTownRoutes.MainGapLimit();
            Assert.That(baseRange, Is.EqualTo(3.19f).Within(0.01f));
            Assert.That(currentAirTime, Is.EqualTo(FullPopNow).Within(0.02f));
            Assert.That(currentHeight, Is.EqualTo(OldTownRoutes.CurrentJumpHeight).Within(0.02f));
            Assert.AreEqual(0.36f, OldTownRoutes.BaseJumpHeight, 0.001f);
            Assert.Greater(OldTownRoutes.CurrentJumpHeight, OldTownRoutes.BaseJumpHeight);
            Assert.That(safeStreetGap, Is.EqualTo(baseRange * OldTownRoutes.StreetGapSafety).Within(0.01f));
            for (int seed = 0; seed < 32; seed++)
            {
                var plan = LayoutPlanner.Plan(seed * 6151, 2, BoardTier.Skateboard, CourseStyle.City);
                foreach (var module in plan.Modules)
                {
                    if (module.Strips.Count >= 3)
                    {
                        float roofGap = module.Strips[1].Gaps[0].Length;
                        Assert.Greater(roofGap, safeStreetGap, $"seed {seed}: roof route should be optional at base physics");
                        Assert.LessOrEqual(roofGap, currentRange * 0.68f + 0.01f);
                    }
                    foreach (var gap in module.Main.Gaps)
                    {
                        Assert.LessOrEqual(gap.Length, safeStreetGap + 0.01f, $"seed {seed}, {module.Kind}, street gap {gap.Length:0.00}m exceeds {safeStreetGap:0.00}m");
                        Assert.Less(gap.Length, minimumRange);
                        Assert.GreaterOrEqual(gap.Drop, -0.1f);
                    }
                    foreach (var strip in module.Strips)
                        foreach (var gap in strip.Gaps) Assert.Less(gap.Length, currentRange * 0.68f + 0.01f, $"seed {seed}, {module.Kind}, optional gap exceeds current jump envelope");
                }
            }
            float optionalRoof = OldTownRoutes.OptionalRoofGap();
            Assert.Greater(optionalRoof, safeStreetGap);
            Assert.LessOrEqual(optionalRoof, currentRange * 0.68f + 0.01f);
        }

        [Test]
        public void StreetLedgesAndStepsFitTheRealisticOllieHeight()
        {
            for (int seed = 0; seed < 24; seed++)
            {
                var plan = LayoutPlanner.Plan(seed * 6151, 2, BoardTier.Skateboard, CourseStyle.City);
                foreach (var module in plan.Modules)
                {
                    foreach (Feature feature in module.Features)
                        if (feature.Kind == FeatureKind.Ledge || feature.Kind == FeatureKind.ManualPad)
                            Assert.LessOrEqual(feature.Height, OldTownRoutes.BaseJumpHeight, $"seed {seed}, {module.Kind} ledge");
                    foreach (Flight flight in module.Flights)
                        Assert.LessOrEqual(LayoutPlanner.StepRise, OldTownRoutes.BaseJumpHeight, $"seed {seed}, {module.Kind} stair step");
                }
            }
        }
    }
}
