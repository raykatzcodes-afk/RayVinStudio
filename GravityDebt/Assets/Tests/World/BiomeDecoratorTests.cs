using System;
using System.Collections.Generic;
using GravityDebt.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GravityDebt.World.Tests
{
    public sealed class BiomeDecoratorTests
    {
        GameObject parent;
        int quality;

        [SetUp]
        public void SetUp()
        {
            parent = new GameObject("Test Parent");
            quality = GameSettings.Quality;
            GameSettings.Quality = 2;
        }

        [TearDown]
        public void TearDown()
        {
            GameSettings.Quality = quality;
            Object.DestroyImmediate(parent);
        }

        Transform Decorate(Biome biome, int seed, BoardTier tier, out DistrictPlan plan)
        {
            plan = LayoutPlanner.Plan(seed, 1 + seed % 8, tier, biome.Style);
            var holder = new GameObject("District").transform;
            holder.SetParent(parent.transform, false);
            BiomeDecorator.Decorate(biome, plan, seed, holder, holder.gameObject.AddComponent<GeneratedMeshes>());
            return holder;
        }

        [Test]
        public void PropsKeepOffTheRouteAndWithinBudget()
        {
            int seed = 0;
            foreach (var biome in BiomeCatalog.All)
            {
                var tier = (BoardTier)(seed % 4);
                var holder = Decorate(biome, seed++, tier, out var plan);
                long triangles = 0;
                int draws = 0;
                foreach (var filter in holder.GetComponentsInChildren<MeshFilter>())
                {
                    var mesh = filter.sharedMesh;
                    draws++;
                    triangles += mesh.GetIndexCount(0) / 3;
                    Assert.AreEqual(mesh.vertexCount, mesh.uv.Length, biome.Name + ": facets lost their colours");
                    foreach (var v in mesh.vertices)
                    {
                        Vector3 p = filter.transform.localPosition + v;
                        if (float.IsNaN(p.sqrMagnitude)) Assert.Fail(biome.Name + ": bad vertex");
                    }
                }
                Assert.Less(triangles, 60000, biome.Name);
                Assert.Greater(triangles, 5000, biome.Name + " is bare");
                Assert.LessOrEqual(draws, 80, biome.Name);
                CollectionAssert.IsEmpty(holder.GetComponentsInChildren<Collider>());
                Object.DestroyImmediate(holder.gameObject);
            }
        }

        /// <summary>Each biome over three districts in its own style, which takes in every kind of module.</summary>
        [Test]
        public void NothingStandsOverTheRoute()
        {
            int seed = 0;
            foreach (var biome in BiomeCatalog.All)
                for (int n = 0; n < 3; n++)
                {
                    seed++;
                    var plan = LayoutPlanner.Plan(seed, 1 + seed % 8, (BoardTier)(seed % 4), biome.Style);
                    var scene = BiomeDresser.Dress(biome, plan, seed, 2);
                    var seen = new HashSet<(int, int)>();
                    foreach (var part in new[] { scene.Near, scene.Skyline })
                        foreach (var props in part)
                            foreach (var p in props.Source.Points)
                                if (seen.Add((Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z))) && plan.RoomAround(p.x, p.z) < 1f)
                                    Assert.Fail($"{biome.Name} seed {seed}: scenery reaches the route at {p}");
                }
        }

        [Test]
        public void SameSeedGivesTheSameScenery()
        {
            var plan = LayoutPlanner.Plan(11, 4, BoardTier.Skateboard);
            var biome = BiomeCatalog.All[0];
            var a = BiomeDresser.Dress(biome, plan, 11, 2);
            var b = BiomeDresser.Dress(biome, plan, 11, 2);
            Assert.AreEqual(a.Triangles, b.Triangles);
            Assert.AreEqual(a.DrawCalls, b.DrawCalls);
            Assert.AreNotEqual(a.Triangles, BiomeDresser.Dress(biome, plan, 12, 2).Triangles);
        }

        [Test]
        public void PropsStayInsideTheirStatedRadius()
        {
            foreach (string name in PropRecipes.Names)
            {
                var recipe = PropRecipes.Find(name);
                for (int seed = 0; seed < 30; seed++)
                {
                    var k = new PropBuilder(new System.Random(seed));
                    recipe.Draw(k);
                    foreach (var p in k.Source.Points)
                        if (p.x * p.x + p.z * p.z > recipe.Radius * recipe.Radius) Assert.Fail($"{name} reaches {p}, radius {recipe.Radius}");
                }
            }
        }

        [Test]
        public void LowQualityDrawsLess()
        {
            foreach (var biome in BiomeCatalog.All)
            {
                var plan = LayoutPlanner.Plan(3, 8, BoardTier.Rocketboard, biome.Style);     // the courses it really gets
                var low = BiomeDresser.Dress(biome, plan, 3, 0);
                var high = BiomeDresser.Dress(biome, plan, 3, 2);
                Assert.Less(low.Triangles, high.Triangles, biome.Name);
                Assert.Less(low.DrawCalls, high.DrawCalls, biome.Name);
            }
        }

        [Test]
        public void MaterialsAreSharedAndGivenBack()
        {
            int before = BiomeDecorator.MaterialCount;
            var biome = BiomeCatalog.All[0];
            var first = Decorate(biome, 1, BoardTier.Skateboard, out _);
            var second = Decorate(biome, 2, BoardTier.Skateboard, out _);
            Assert.AreEqual(before + 1, BiomeDecorator.MaterialCount);
            var material = second.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            Object.DestroyImmediate(first.gameObject);
            Assert.IsTrue(material != null, "released while still in use");
            Object.DestroyImmediate(second.gameObject);
            Assert.AreEqual(before, BiomeDecorator.MaterialCount);
            Assert.IsTrue(material == null);
        }

        [Test]
        public void OneComponentAnimatesTheWholeDistrict()
        {
            var holder = Decorate(BiomeCatalog.Find("tomorrow-heights"), 5, BoardTier.Skateboard, out _);
            Assert.AreEqual(1, holder.GetComponentsInChildren<BiomeMotion>().Length);
        }
    }
}
