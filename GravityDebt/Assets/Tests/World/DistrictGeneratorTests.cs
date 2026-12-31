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
            foreach (string name in new[] { "District Sun", "District Sky" })
                if (GameObject.Find(name) is GameObject left) Object.DestroyImmediate(left);
        }

        [Test]
        public void FillsInLevelInfo([Values] BoardTier tier)
        {
            var generator = new DistrictGenerator();
            var info = generator.Build(5, 6, tier, parent.transform);
            var biome = BiomeCatalog.Pick(5, 6, tier);
            Assert.AreEqual(biome.Id, info.BiomeId);
            Assert.AreEqual(biome.Name, info.BiomeName);
            Assert.AreEqual(biome.Ride, info.RideKind);
            Assert.IsNotEmpty(info.DistrictName);
            Assert.IsNotEmpty(info.Checkpoints);
            Assert.That(info.EnemySpots.Count, Is.InRange(6, 30));
            Assert.That(info.BoosterSpots.Count, Is.InRange(4, 12));
            Assert.Less(info.KillHeight, info.ExitPosition.y);
            Assert.Less(info.ExitPosition.y, info.SpawnPosition.y);
            Assert.GreaterOrEqual(generator.KillHeightAt(info.SpawnPosition), info.KillHeight - 0.01f);
            Assert.That(info.SpawnPosition.y - generator.KillHeightAt(info.SpawnPosition), Is.InRange(5f, 60f));
            foreach (var checkpoint in info.Checkpoints)
            {
                Assert.IsTrue(checkpoint.IsChildOf(parent.transform));
                Assert.Less(generator.KillHeightAt(checkpoint.position), checkpoint.position.y - 5f);
            }
        }

        [Test]
        public void SpotsStandOnTheGround()
        {
            for (int seed = 0; seed < 5; seed++)
            {
                var info = new DistrictGenerator().Build(seed, 4, BoardTier.Skateboard, parent.transform);
                foreach (var spots in new[] { info.EnemySpots, info.BoosterSpots })
                    foreach (var spot in spots)
                    {
                        Vector3 up = spot.Rotation * Vector3.up;
                        Assert.IsTrue(Physics.Raycast(spot.Position + up, -up, out var hit, 2f, 1, QueryTriggerInteraction.Ignore), info.BiomeName + " " + spot.Position);
                        Assert.AreEqual(1f, hit.distance, 0.15f, info.BiomeName);
                    }
                Object.DestroyImmediate(parent.transform.GetChild(0).gameObject);
            }
        }

        [Test]
        public void NothingInvisibleSpansAPipe()
        {
            var generator = new DistrictGenerator();
            int pipes = 0;
            for (int seed = 0; seed < 12 && pipes < 4; seed++)
            {
                generator.Build(seed, 6, BoardTier.Skateboard, parent.transform);
                foreach (var m in generator.LastPlan.Modules)
                {
                    if (m.Main.Section != SectionKind.Pipe) continue;
                    pipes++;
                    float z = m.Length * 0.5f;
                    Vector2 floor = m.Main.Point(z, 0f), lip = m.Main.Point(z, 1f);
                    if (lip.y - floor.y < 2f) continue;
                    // From just over the floor to above the lips, straight up.
                    var node = System.Array.Find(parent.GetComponentsInChildren<MeshCollider>(), c => c.name == "Ground Collider" && c.transform.parent.name.StartsWith(m.Index.ToString("00") + " "));
                    Assert.IsNotNull(node, "no collider for module " + m.Index);
                    var frame = node.transform;
                    Vector3 from = frame.TransformPoint(m.Curl(new Vector3(floor.x, floor.y + 0.5f, z)));
                    float reach = lip.y - floor.y + 1f;
                    Assert.IsFalse(node.Raycast(new Ray(from, Vector3.up), out var hit, reach), "seed " + seed + " module " + m.Index + " blocked at " + hit.distance);
                    Assert.IsTrue(node.Raycast(new Ray(from, Vector3.down), out _, 1.5f), "no floor");
                }
                Object.DestroyImmediate(parent.transform.GetChild(0).gameObject);
            }
            Assert.Greater(pipes, 0);
        }

        [Test]
        public void MeshesFaceTheWayTheirNormalsSay()
        {
            new DistrictGenerator().Build(6, 8, BoardTier.Rocketboard, parent.transform);
            foreach (var filter in parent.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                Vector3[] vertices = mesh.vertices, normals = mesh.normals;
                int[] triangles = mesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = vertices[triangles[i]];
                    var face = Vector3.Cross(vertices[triangles[i + 1]] - a, vertices[triangles[i + 2]] - a);
                    if (float.IsNaN(face.sqrMagnitude) || Vector3.Dot(face, normals[triangles[i]]) < 0f) Assert.Fail(filter.name + " in " + filter.transform.parent.name);
                }
            }
        }

        [Test]
        public void WaterIsSolidAndOnTheWaterLayer()
        {
            var generator = new DistrictGenerator();
            Biome shore = null;
            foreach (var biome in BiomeCatalog.All) if (biome.Style == CourseStyle.Shore) { shore = biome; break; }
            int found = 0;
            for (int seed = 0; seed < 5; seed++)
            {
                generator.Build(seed, 5, BoardTier.Hoverboard, shore, parent.transform);
                foreach (var collider in parent.GetComponentsInChildren<MeshCollider>())
                {
                    bool water = collider.name == "Water Collider";
                    Assert.AreEqual(water ? DistrictGenerator.WaterLayer : 0, collider.gameObject.layer, collider.name);
                    if (water) found++;
                }
                Object.DestroyImmediate(parent.transform.GetChild(0).gameObject);
            }
            Assert.Greater(found, 0);
        }

        [Test]
        public void GrindRailsAreInWorldSpaceNearTheirModule()
        {
            var generator = new DistrictGenerator();
            generator.Build(3, 4, BoardTier.Skateboard, parent.transform);
            var rails = parent.GetComponentsInChildren<GrindRail>();
            Assert.Greater(rails.Length, 10);
            var root = parent.transform.GetChild(0);
            foreach (var rail in rails)
            {
                Assert.GreaterOrEqual(rail.Points.Length, 2);
                foreach (var point in rail.Points)
                {
                    var local = root.InverseTransformPoint(point);
                    Assert.Less(generator.LastPlan.RoomAround(local.x, local.z), 1f, rail.transform.parent.name);
                }
            }
        }

        [Test]
        public void SkyAndWeatherFollowTheBiome()
        {
            var lens = new GameObject("Lens").AddComponent<Camera>();
            lens.transform.SetParent(parent.transform);
            foreach (var biome in BiomeCatalog.All)
            {
                DistrictAtmosphere.Apply(biome);
                DistrictAtmosphere.ApplyTo(lens, biome);
                Assert.AreEqual(biome.Theme.Horizon, RenderSettings.fogColor, biome.Name);
                var sky = GameObject.Find("District Sky");
                var weather = sky.GetComponentInChildren<ParticleSystem>(true);
                Assert.AreEqual(biome.Weather != Weather.None, weather.gameObject.activeSelf, biome.Name);
                Assert.LessOrEqual(weather.main.maxParticles, 2000, biome.Name);
            }
            Object.DestroyImmediate(GameObject.Find("District Sky"));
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

        [Test]
        public void MaterialsOfPastThemesAreLetGo()
        {
            foreach (var biome in BiomeCatalog.All)
            {
                Palette.KeepOnly(biome.Theme);
                foreach (Surface surface in System.Enum.GetValues(typeof(Surface))) Palette.MaterialFor(biome.Theme, surface, biome.Glow);
                Assert.LessOrEqual(Palette.CachedCount, System.Enum.GetValues(typeof(Surface)).Length, biome.Name);
            }
        }
    }
}
