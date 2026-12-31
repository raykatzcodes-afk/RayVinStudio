using System;
using System.Collections.Generic;
using GravityDebt.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GravityDebt.World.Tests
{
    public sealed class DistrictGeneratorTests
    {
        GameObject parent;

        [SetUp]
        public void SetUp()
        {
            parent = new GameObject("Test Parent");
            parent.transform.SetPositionAndRotation(new Vector3(40f, 7f, -25f), Quaternion.Euler(0f, 30f, 0f));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(parent);
            if (RenderSettings.sun != null) Object.DestroyImmediate(RenderSettings.sun.gameObject);
        }

        [Test]
        public void FillsInLevelInfo([Values] BoardTier tier)
        {
            var info = new DistrictGenerator().Build(5, 6, tier, parent.transform);
            Assert.IsNotEmpty(info.DistrictName);
            Assert.IsNotEmpty(info.Checkpoints);
            Assert.Less(info.KillHeight, info.ExitPosition.y);
            Assert.Less(info.ExitPosition.y, info.SpawnPosition.y);
            foreach (var checkpoint in info.Checkpoints) Assert.IsTrue(checkpoint.IsChildOf(parent.transform));
        }

        [Test]
        public void MeshesAreFiniteAndFaceTheWayTheirNormalsSay([Values] BoardTier tier)
        {
            for (int seed = 0; seed < 4; seed++)
            {
                var plan = LayoutPlanner.Plan(seed, 8, tier);
                foreach (var module in plan.Modules)
                    foreach (var part in ModuleShaper.Shape(plan, module).Solid)
                    {
                        var mesh = part.Value.ToMesh("test");
                        CheckMesh(mesh, $"{tier} seed {seed} {module.Index} {module.Kind} {part.Key}");
                        Object.DestroyImmediate(mesh);
                    }
            }
        }

        static void CheckMesh(Mesh mesh, string where)
        {
            Vector3[] vertices = mesh.vertices, normals = mesh.normals;
            int[] triangles = mesh.triangles;
            foreach (var v in vertices)
                if (float.IsNaN(v.sqrMagnitude) || float.IsInfinity(v.sqrMagnitude)) Assert.Fail(where + ": bad vertex");
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]];
                var face = Vector3.Cross(vertices[triangles[i + 1]] - a, vertices[triangles[i + 2]] - a);
                if (Vector3.Dot(face, normals[triangles[i]]) <= 0f) Assert.Fail(where + ": triangle faces away from its normal");
            }
        }

        [Test]
        public void GroundIsSolidAndUnderfootAlongTheLane([Values] BoardTier tier)
        {
            var generator = new DistrictGenerator();
            generator.Build(9, 5, tier, parent.transform);
            var root = parent.transform.GetChild(0);
            Physics.SyncTransforms();
            foreach (var m in generator.LastPlan.Modules)
            {
                if (m.Bowl) continue;
                // Either side of both seams, off-centre so ramps and gates in the middle do not matter.
                foreach (float z in new[] { 0.05f, m.Length - 0.05f })
                {
                    if (m.Turn != 0 && z > 1f) continue;
                    var ground = new Vector3(5f, m.HeightAt(z), z);
                    var from = root.TransformPoint(m.ToDistrict(ground + Vector3.up * 0.2f));
                    Assert.IsTrue(Physics.Raycast(from, Vector3.down, out var hit, 1f, 1, QueryTriggerInteraction.Ignore), $"{m.Index} {m.Kind} z {z}");
                    Assert.AreEqual(0.2f, hit.distance, 0.02f, $"{m.Index} {m.Kind} z {z}");
                    Assert.Greater(hit.normal.y, 0.95f, $"{m.Index} {m.Kind} z {z}");
                }
            }
        }

        [Test]
        public void WaterIsSolidAndOnTheWaterLayer()
        {
            var generator = new DistrictGenerator();
            int found = 0;
            for (int seed = 0; seed < 5; seed++) generator.Build(seed, 3, BoardTier.Hoverboard, parent.transform);
            foreach (var collider in parent.GetComponentsInChildren<MeshCollider>())
            {
                bool water = collider.name == Surface.Water.ToString();
                Assert.AreEqual(water ? DistrictGenerator.WaterLayer : 0, collider.gameObject.layer, collider.name);
                if (water) found++;
            }
            Assert.Greater(found, 0);
        }

        [Test]
        public void GrindRailsAreInWorldSpace()
        {
            var generator = new DistrictGenerator();
            generator.Build(3, 4, BoardTier.Skateboard, parent.transform);
            var rails = parent.GetComponentsInChildren<GrindRail>();
            Assert.Greater(rails.Length, 20);
            foreach (var rail in rails)
            {
                Assert.GreaterOrEqual(rail.Points.Length, 2);
                var module = generator.LastPlan.Modules[rail.transform.parent.GetSiblingIndex()];
                foreach (var point in rail.Points)
                {
                    var local = rail.transform.InverseTransformPoint(point);
                    Assert.That(local.x, Is.InRange(-17f, 17f));
                    Assert.That(local.z, Is.InRange(-5f, module.Length + 5f));
                }
            }
        }

        [Test]
        public void RebuildingKeepsOneSunAndDestroyingChildrenFreesMeshes()
        {
            var generator = new DistrictGenerator();
            generator.Build(1, 1, BoardTier.Skateboard, parent.transform);
            var firstSun = RenderSettings.sun;
            var meshes = new List<Mesh>();
            foreach (var filter in parent.GetComponentsInChildren<MeshFilter>()) meshes.Add(filter.sharedMesh);

            Object.DestroyImmediate(parent.transform.GetChild(0).gameObject);
            foreach (var mesh in meshes) Assert.IsTrue(mesh == null);

            generator.Build(2, 2, BoardTier.Skateboard, parent.transform);
            Assert.AreSame(firstSun, RenderSettings.sun);
            Assert.AreEqual(1, parent.transform.childCount);
        }
    }
}
