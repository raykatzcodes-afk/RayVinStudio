using System;
using System.Collections.Generic;
using GravityDebt.Core;
using NUnit.Framework;
using UnityEngine;

namespace GravityDebt.World.Tests
{
    public sealed class LayoutPlannerTests
    {
        const int Seeds = 12;

        /// <summary>Every style at every depth, tiers taking turns: 960 districts in all.</summary>
        static IEnumerable<DistrictPlan> Plans(int seeds = Seeds)
        {
            foreach (CourseStyle style in Enum.GetValues(typeof(CourseStyle)))
                for (int depth = 1; depth <= 8; depth++)
                    for (int seed = 0; seed < seeds; seed++)
                        yield return LayoutPlanner.Plan(seed * 7919, depth, (BoardTier)((seed + depth) % 4), style);
        }

        static string Where(DistrictPlan p, RouteModule m = null) => $"{p.Style} {p.Tier} depth {p.Depth} {p.Name}" + (m == null ? "" : $" module {m.Index} {m.Kind}");

        [Test]
        public void SameInputsGiveTheSameDistrict()
        {
            foreach (CourseStyle style in Enum.GetValues(typeof(CourseStyle)))
            {
                DistrictPlan a = LayoutPlanner.Plan(77, 5, BoardTier.Hoverboard, style), b = LayoutPlanner.Plan(77, 5, BoardTier.Hoverboard, style);
                Assert.AreEqual(a.Name, b.Name);
                Assert.AreEqual(a.Modules.Count, b.Modules.Count);
                for (int i = 0; i < a.Modules.Count; i++)
                {
                    Assert.AreEqual(a.Modules[i].Kind, b.Modules[i].Kind);
                    Assert.AreEqual(a.Modules[i].Entry, b.Modules[i].Entry);
                    CollectionAssert.AreEqual(a.Modules[i].Features, b.Modules[i].Features);
                    CollectionAssert.AreEqual(a.Modules[i].Coins, b.Modules[i].Coins);
                }
                CollectionAssert.AreEqual(a.EnemySpots, b.EnemySpots);
                CollectionAssert.AreEqual(a.BoosterSpots, b.BoosterSpots);
                Assert.AreNotEqual(a.RouteLength, LayoutPlanner.Plan(78, 5, BoardTier.Hoverboard, style).RouteLength);
            }
        }

        [Test]
        public void ModulesMeetFlush()
        {
            foreach (var plan in Plans())
            {
                Assert.AreEqual(ModuleKind.Spawn, plan.Modules[0].Kind);
                Assert.AreEqual(ModuleKind.Exit, plan.Modules[plan.Modules.Count - 1].Kind);
                for (int i = 1; i < plan.Modules.Count; i++)
                {
                    RouteModule a = plan.Modules[i - 1], b = plan.Modules[i];
                    Assert.Less(Vector3.Distance(a.ExitPoint, b.Entry), 0.02f, Where(plan, b));
                    Assert.Less(Mathf.Abs(Mathf.DeltaAngle(a.ExitYaw, b.Yaw)), 0.05f, Where(plan, b));
                    Assert.AreEqual(a.ExitHalf, b.EntryHalf, 0.01f, Where(plan, b));
                    Assert.AreEqual(0f, b.HeightAt(0f), 0.001f, Where(plan, b));
                }
            }
        }

        [Test]
        public void GapsCanBeCleared()
        {
            foreach (var plan in Plans())
            {
                var budget = TierBudget.For(plan.Tier, plan.Depth);
                foreach (var m in plan.Modules)
                    foreach (var gap in m.Gaps)
                    {
                        Assert.LessOrEqual(gap.Length, budget.MaxGap + 0.01f, Where(plan, m));
                        // Broken paving may stand a little proud on the far side.
                        Assert.GreaterOrEqual(gap.Drop, -0.1f, Where(plan, m) + ": landing above the take-off");
                    }
            }
        }

        [Test]
        public void RoadIsNeverTooSteepOrTooNarrow()
        {
            foreach (var plan in Plans())
                foreach (var m in plan.Modules)
                {
                    foreach (var strip in m.Strips)
                        foreach (var deck in strip.Decks)
                            for (int i = 1; i < deck.Length; i++)
                            {
                                Assert.Greater(deck[i].x, deck[i - 1].x, Where(plan, m));
                                Assert.LessOrEqual(Mathf.Abs(deck[i].y - deck[i - 1].y) / (deck[i].x - deck[i - 1].x), LayoutPlanner.MaxSlope + 0.01f, Where(plan, m));
                            }
                    if (m.IsHub) continue;
                    for (float z = 0f; z <= m.Length; z += 2f) Assert.That(m.Main.Half.At(z) * 2f, Is.InRange(3f, 30.5f), Where(plan, m) + " width");
                }
        }

        [Test]
        public void RouteFitsTheTimeAndEndsLower()
        {
            foreach (var plan in Plans())
            {
                Assert.LessOrEqual(plan.RouteLength, LayoutPlanner.MaxRoute(plan.Depth) + 0.5f, Where(plan));
                Assert.Greater(plan.RouteLength, 250f, Where(plan));
                Assert.Greater(plan.LowestPoint, -260f, Where(plan));
                var exit = plan.Modules[plan.Modules.Count - 1];
                Assert.Less(exit.ExitPoint.y, 0f, Where(plan));
            }
        }

        [Test]
        public void RoutesNeverRunIntoThemselves()
        {
            foreach (var plan in Plans(4))
                for (int i = 0; i < plan.Track.Count; i += 2)
                    for (int j = i + 1; j < plan.Track.Count; j += 2)
                    {
                        TrackSample a = plan.Track[i], b = plan.Track[j];
                        if (b.Module - a.Module < 2) continue;
                        float dx = a.Position.x - b.Position.x, dz = a.Position.z - b.Position.z;
                        if (dx * dx + dz * dz > 16f) continue;      // centre lines on top of each other
                        Assert.Greater(Mathf.Abs(a.Position.y - b.Position.y), LayoutPlanner.CrossingHeight - 2f, Where(plan) + $" modules {a.Module} and {b.Module}");
                    }
        }

        [Test]
        public void EnemySpotsAreClearAndFair()
        {
            foreach (var plan in Plans())
            {
                Assert.That(plan.EnemySpots.Count, Is.InRange(6, 30), Where(plan));
                var spawn = plan.Modules[0].ToDistrict(new Vector3(0f, 0f, DistrictGenerator.SpawnZ));
                foreach (var spot in plan.EnemySpots)
                {
                    var m = plan.Modules[spot.Module];
                    string where = Where(plan, m) + " at " + spot.Position;
                    Assert.Greater(Vector3.Distance(spot.Position, spawn), 25f, where);
                    Assert.Greater(spot.HalfWidth, 1f, where);
                    Assert.Greater(spot.Length, 3f, where);
                    CheckDirections(spot, where);
                    foreach (var other in plan.BoosterSpots) Assert.Greater(Vector3.Distance(spot.Position, other.Position), 8f, where);

                    float start = 0f;
                    foreach (var module in plan.Modules)
                    {
                        foreach (var gap in module.Gaps)
                        {
                            float from = spot.Along - start;
                            Assert.IsFalse(from < gap.End + 10f && from + spot.Length > gap.Start, where + " crosses a gap or stands on its landing");
                        }
                        start += module.Length;
                    }
                }
            }
        }

        [Test]
        public void BoosterSpotsPointAlongTheWay()
        {
            foreach (var plan in Plans())
            {
                Assert.That(plan.BoosterSpots.Count, Is.InRange(4, 12), Where(plan));
                foreach (var spot in plan.BoosterSpots) CheckDirections(spot, Where(plan) + " booster at " + spot.Position);
            }
        }

        static void CheckDirections(PlannedSpot spot, string where)
        {
            Assert.AreEqual(1f, spot.Forward.magnitude, 0.01f, where);
            Assert.AreEqual(1f, spot.Up.magnitude, 0.01f, where);
            Assert.AreEqual(0f, Vector3.Dot(spot.Forward, spot.Up), 0.02f, where);
            Assert.Greater(spot.Up.y, 0.8f, where);
        }

        /// <summary>The Hazards module drops crowded spots. Enough must be left over for each depth.</summary>
        [Test]
        public void EnoughSpotsSurviveTheHazardRules()
        {
            foreach (CourseStyle style in Enum.GetValues(typeof(CourseStyle)))
                foreach (int depth in new[] { 1, 8 })
                {
                    float sum = 0f;
                    for (int seed = 0; seed < 20; seed++)
                    {
                        var plan = LayoutPlanner.Plan(seed * 31, depth, (BoardTier)((depth - 1) / 2), style);
                        var spawn = plan.Modules[0].ToDistrict(new Vector3(0f, 0f, DistrictGenerator.SpawnZ));
                        var exit = plan.Modules[plan.Modules.Count - 1];
                        var gate = exit.ToDistrict(new Vector3(0f, exit.HeightAt(DistrictGenerator.GateZ(exit)), DistrictGenerator.GateZ(exit)));
                        foreach (var spot in plan.EnemySpots)
                            if (Vector3.Distance(spot.Position, spawn) > 24f && Vector3.Distance(spot.Position, gate) > 10f) sum++;
                    }
                    Assert.GreaterOrEqual(sum / 20f, depth == 1 ? 8f : 12f, $"{style} depth {depth}");
                }
        }

        [Test]
        public void StylesUseManyDifferentModules()
        {
            var all = new HashSet<ModuleKind>();
            var perStyle = new Dictionary<CourseStyle, HashSet<ModuleKind>>();
            int bends = 0, forks = 0;
            foreach (var plan in Plans())
            {
                if (!perStyle.TryGetValue(plan.Style, out var kinds)) perStyle[plan.Style] = kinds = new HashSet<ModuleKind>();
                foreach (var m in plan.Modules)
                {
                    all.Add(m.Kind);
                    kinds.Add(m.Kind);
                    if (m.Bends.Count > 0) bends++;
                    if (m.Kind == ModuleKind.Fork) forks++;
                }
            }
            Assert.GreaterOrEqual(all.Count, 24);
            Assert.GreaterOrEqual(perStyle.Count, 10);
            Assert.Greater(bends, 500);
            Assert.Greater(forks, 100);
            foreach (var a in perStyle)
                foreach (var b in perStyle)
                    if (a.Key != b.Key) Assert.IsFalse(a.Value.SetEquals(b.Value), $"{a.Key} and {b.Key} are built from the same parts");
        }

        [Test]
        public void CoinsFloatOverGroundOrGaps()
        {
            foreach (var plan in Plans(5))
            {
                int coins = 0;
                foreach (var m in plan.Modules)
                    foreach (var coin in m.Coins)
                    {
                        coins++;
                        if (m.Bowl) continue;
                        Assert.That(coin.z, Is.InRange(-0.1f, m.Length + 0.1f), Where(plan, m));
                        float ground = m.SurfaceAt(coin.x, coin.z);
                        if (!float.IsNaN(ground)) Assert.That(coin.y - ground, Is.InRange(0.2f, 9f), Where(plan, m) + " coin " + coin);
                    }
                Assert.Greater(coins, 40, Where(plan));
            }
        }

        [Test]
        public void ShapesHaveSoundTriangles()
        {
            int seed = 0;
            foreach (CourseStyle style in Enum.GetValues(typeof(CourseStyle)))
                foreach (int depth in new[] { 2, 8 })
                {
                    var plan = LayoutPlanner.Plan(seed++, depth, (BoardTier)(seed % 4), style);
                    foreach (var m in plan.Modules)
                    {
                        var shape = ModuleShaper.Shape(plan, m);
                        CheckPoints(shape.Solid, Where(plan, m) + " solid");
                        foreach (var part in shape.Visual) CheckPoints(part.Value, Where(plan, m) + " " + part.Key);
                        foreach (var line in shape.GrindLines)
                        {
                            Assert.GreaterOrEqual(line.Length, 2, Where(plan, m));
                            for (int i = 1; i < line.Length; i++) Assert.Greater((line[i] - line[i - 1]).magnitude, 0.001f, Where(plan, m) + " grind line stands still");
                        }
                    }
                }
        }

        static void CheckPoints(MeshBuilder mesh, string where)
        {
            foreach (var p in mesh.Points)
                if (float.IsNaN(p.sqrMagnitude) || p.sqrMagnitude > 1e6f) Assert.Fail(where + ": bad point " + p);
            Assert.AreEqual(0, mesh.Triangles.Count % 3, where);
            foreach (int i in mesh.Triangles)
                if (i < 0 || i >= mesh.Points.Count) Assert.Fail(where + ": bad index");
        }

        /// <summary>Drops a plumb line onto the collision mesh either side of every seam: no step, no hole.</summary>
        [Test]
        public void CollisionIsUnderfootAtEverySeam()
        {
            int seed = 40;
            foreach (CourseStyle style in Enum.GetValues(typeof(CourseStyle)))
            {
                var plan = LayoutPlanner.Plan(seed++, 6, (BoardTier)(seed % 4), style);
                foreach (var m in plan.Modules)
                {
                    if (m.Bowl) continue;
                    var solid = ModuleShaper.Shape(plan, m).Solid;
                    foreach (float z in new[] { 0.05f, m.Length - 0.05f })
                    {
                        if (z > 1f && (m.Turn != 0 || m.Kind == ModuleKind.Exit)) continue;
                        float half = z < 1f ? m.EntryHalf : m.ExitHalf;
                        foreach (float u in new[] { -0.6f, 0.05f, 0.6f })
                        {
                            Vector3 at = m.Curl(new Vector3(u * half, m.HeightAt(z), z));
                            Assert.AreEqual(at.y, TopUnder(solid, at + Vector3.up * 0.5f), 0.06f, Where(plan, m) + $" z {z} u {u}");
                        }
                    }
                }
            }
        }

        /// <summary>Highest upward-facing surface at or below a point.</summary>
        static float TopUnder(MeshBuilder mesh, Vector3 at)
        {
            float best = float.NegativeInfinity;
            var p = mesh.Points;
            var t = mesh.Triangles;
            for (int i = 0; i < t.Count; i += 3)
            {
                Vector3 a = p[t[i]], b = p[t[i + 1]], c = p[t[i + 2]], n = Vector3.Cross(b - a, c - a);
                if (n.y <= 1e-5f) continue;
                float E(Vector3 f, Vector3 g) => (g.z - f.z) * (at.x - f.x) - (g.x - f.x) * (at.z - f.z);
                if (E(a, b) < -1e-3f || E(b, c) < -1e-3f || E(c, a) < -1e-3f) continue;
                float y = a.y - (n.x * (at.x - a.x) + n.z * (at.z - a.z)) / n.y;
                if (y <= at.y) best = Mathf.Max(best, y);
            }
            return best;
        }
    }
}
