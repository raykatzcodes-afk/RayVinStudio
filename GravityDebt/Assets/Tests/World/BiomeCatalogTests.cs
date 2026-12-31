using System;
using System.Collections.Generic;
using System.Linq;
using GravityDebt.Core;
using NUnit.Framework;
using UnityEngine;

namespace GravityDebt.World.Tests
{
    public sealed class BiomeCatalogTests
    {
        [Test]
        public void HasManyPlacesWithTheirOwnIdsAndNames()
        {
            Assert.GreaterOrEqual(BiomeCatalog.All.Count, 44);
            Assert.AreEqual(BiomeCatalog.All.Count, BiomeCatalog.All.Select(b => b.Id).Distinct().Count());
            Assert.AreEqual(BiomeCatalog.All.Count, BiomeCatalog.All.Select(b => b.Name.ToLowerInvariant()).Distinct().Count());
            foreach (var b in BiomeCatalog.All) Assert.AreSame(b, BiomeCatalog.Find(b.Id));
            Assert.IsNull(BiomeCatalog.Find("nowhere"));
            Assert.IsNull(BiomeCatalog.Find(null));
        }

        [Test]
        public void EveryPropAndSkylineCanBeDrawn()
        {
            Assert.GreaterOrEqual(PropRecipes.Count, 60);
            var used = new HashSet<string>();
            foreach (var b in BiomeCatalog.All)
            {
                Assert.GreaterOrEqual(b.Props.Distinct().Count(), 3, b.Name);
                Assert.IsTrue(b.Props.Any(p => !PropRecipes.Find(p)?.Floats ?? false), b.Name + " has nothing standing");
                foreach (string p in b.Props) { Assert.IsNotNull(PropRecipes.Find(p), b.Name + ": " + p); used.Add(p); }
                foreach (string s in BiomeCatalog.LookOf(b).Skyline.Split('+')) Assert.IsTrue(Skylines.Has(s), b.Name + ": " + s);
            }
            CollectionAssert.IsEmpty(PropRecipes.Names.Except(used), "recipes no biome uses");
        }

        [Test]
        public void EveryRunStartsInTheTownAndItsPlacesAreAllThere()
        {
            foreach (int seed in new[] { 1, 11, 23, 99, 296, 518, 4242, 90001 })
            {
                var town = BiomeCatalog.Pick(seed, 1, BoardTier.Skateboard);
                Assert.AreEqual(StarterTownMap.BiomeId, town.Id);
                var plan = LayoutPlanner.Plan(seed, 1, BoardTier.Skateboard, town.Style);
                var used = BiomeDresser.Dress(town, plan, seed, 0).Used;
                foreach (var place in StarterTownMap.Landmarks) Assert.IsTrue(used.Contains(place.Name), "seed " + seed + ": " + place.Name);
            }
        }

        [Test]
        public void SkylinesDiffer()
        {
            var seen = BiomeCatalog.All.Select(b => BiomeCatalog.LookOf(b)).Select(l => l.Skyline + l.SkylineHeight);
            Assert.AreEqual(BiomeCatalog.All.Count, seen.Distinct().Count());
        }

        [Test]
        public void SurfacesCanBeToldApart()
        {
            var problems = new List<string>();
            foreach (var b in BiomeCatalog.All)
            {
                var t = b.Theme;
                var rail = Palette.ColourOf(t, Surface.Rail);
                void Apart(string what, Color x, Color y, float least)
                { float d = Difference(x, y); if (d < least) problems.Add($"{b.Id}: {what} {d:0.0} < {least}"); }
                Apart("ground/ramp", t.Ground, t.Ramp, 18f);
                Apart("ground/rail", t.Ground, rail, 18f);
                Apart("ramp/rail", t.Ramp, rail, 18f);
                Apart("ground/accent", t.Ground, t.Accent, 35f);
                Apart("ramp/accent", t.Ramp, t.Accent, 30f);
                Apart("ground/edge", t.Ground, t.Edge, 9f);
                var nine = new[] { t.Sky, t.Horizon, t.Sun, t.Ground, t.Edge, t.Ramp, t.Accent, t.Masonry, t.Water };
                for (int i = 0; i < 9; i++) for (int j = i + 1; j < 9; j++) Apart("colours " + i + "," + j, nine[i], nine[j], 4f);
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>CIE76 colour difference; about 2 is just visible.</summary>
        static float Difference(Color a, Color b) => (Lab(a) - Lab(b)).magnitude;

        static Vector3 Lab(Color c)
        {
            float L(float v) => v <= 0.04045f ? v / 12.92f : (float)Math.Pow((v + 0.055f) / 1.055f, 2.4);
            float F(float v) => v > 0.008856f ? (float)Math.Pow(v, 1.0 / 3) : 7.787f * v + 16f / 116f;
            float r = L(c.r), g = L(c.g), bl = L(c.b);
            float x = F((0.4124f * r + 0.3576f * g + 0.1805f * bl) / 0.9505f), y = F(0.2126f * r + 0.7152f * g + 0.0722f * bl), z = F((0.0193f * r + 0.1192f * g + 0.9505f * bl) / 1.089f);
            return new Vector3(116f * y - 16f, 500f * (x - y), 200f * (y - z));
        }

        [Test]
        public void SnowSandAndStreetAreAllCovered()
        {
            Assert.GreaterOrEqual(BiomeCatalog.All.Count(b => b.Ride == RideKind.Snow), 5);
            Assert.GreaterOrEqual(BiomeCatalog.All.Count(b => b.Ride == RideKind.Sand), 4);
            Assert.Greater(BiomeCatalog.All.Count(b => b.Ride == RideKind.Street), 20);
            foreach (CourseStyle style in Enum.GetValues(typeof(CourseStyle)))
                Assert.IsTrue(BiomeCatalog.All.Any(b => b.Style == style), style.ToString());
        }

        [Test]
        public void RunsNeverRepeatAPlaceOrAStyleInARow()
        {
            var seen = new HashSet<string>();
            for (int seed = 0; seed < 2000; seed++)
            {
                var run = new HashSet<string>();
                Biome last = null;
                for (int depth = 1; depth <= 8; depth++)
                {
                    var b = BiomeCatalog.Pick(seed, depth, (BoardTier)((depth - 1) / 2));
                    foreach (BoardTier tier in Enum.GetValues(typeof(BoardTier)))
                        if (BiomeCatalog.Pick(seed, depth, tier) != b) Assert.Fail($"seed {seed} depth {depth}: tier changes the place");
                    if (!run.Add(b.Id)) Assert.Fail($"seed {seed} depth {depth}: {b.Name} twice");
                    if (depth < b.MinDepth || depth > b.MaxDepth) Assert.Fail($"{b.Name} at depth {depth}");
                    if (last != null && last.Style == b.Style && b.Id != "old-town-heights") Assert.Fail($"seed {seed} depth {depth}: {b.Style} twice running");
                    last = b;
                    seen.Add(b.Id);
                }
            }
            Assert.AreEqual(BiomeCatalog.All.Count, seen.Count, "some places never come up");
        }
    }
}
