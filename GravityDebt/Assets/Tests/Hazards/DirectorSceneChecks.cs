using GravityDebt.Core;
using GravityDebt.Hazards;
using NUnit.Framework;
using UnityEngine;

namespace GravityDebt.Hazards.Tests
{
    /// <summary>Builds real objects, so these need the editor.</summary>
    public class DirectorSceneChecks
    {
        GameObject level;
        HazardDirector director;

        [SetUp]
        public void Before() { level = new GameObject("Level"); director = HazardDirector.Create(); }

        [TearDown]
        public void After()
        {
            if (director != null) Object.DestroyImmediate(director.gameObject);
            if (level != null) Object.DestroyImmediate(level);
        }

        static LevelInfo Info()
        {
            var info = new LevelInfo { ExitPosition = new Vector3(0f, 0f, 5000f), BiomeId = "test", RideKind = RideKind.Snow };
            for (int i = 1; i <= 40; i++)
            {
                info.EnemySpots.Add(new Spot { Position = new Vector3(0f, 0f, 60f * i), Rotation = Quaternion.identity, HalfWidth = 4f, Length = 24f });
                info.BoosterSpots.Add(new Spot { Position = new Vector3(0f, 0f, 60f * i + 30f), Rotation = Quaternion.identity, HalfWidth = 4f, Length = 24f });
            }
            return info;
        }

        [Test]
        public void BuildsEverythingUnderTheLevelWithoutColliders()
        {
            for (int seed = 0; seed < 4; seed++)
            {
                director.Populate(Info(), seed, 8, BoardTier.Skateboard, null, level.transform);
                Assert.That(director.EnemyCount, Is.GreaterThan(20));
                Assert.That(director.BoosterCount, Is.EqualTo(40));
                Assert.That(level.GetComponentsInChildren<Collider>(true), Is.Empty);
                foreach (var filter in level.GetComponentsInChildren<MeshFilter>(true))
                    Assert.That(filter.sharedMesh != null && filter.sharedMesh.vertexCount > 0, Is.True, filter.name);
            }
        }

        [Test]
        public void ClearLeavesNothing()
        {
            director.Populate(Info(), 1, 5, BoardTier.Skateboard, null, level.transform);
            director.Clear();
            Assert.That(level.transform.childCount, Is.EqualTo(0));
            Assert.That(director.EnemyCount + director.BoosterCount, Is.EqualTo(0));
            director.Clear();
        }
    }
}
