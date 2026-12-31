using System.Linq;
using GravityDebt.Core;
using GravityDebt.Hazards;
using NUnit.Framework;
using UnityEngine;

namespace GravityDebt.Hazards.Tests
{
    public class PlannerTests
    {
        static LevelInfo Level(int spots = 30, float halfWidth = 4f, float length = 24f)
        {
            var level = new LevelInfo { SpawnPosition = Vector3.zero, ExitPosition = new Vector3(0f, 0f, 2000f) };
            for (int i = 0; i < spots; i++)
            {
                level.EnemySpots.Add(new Spot { Position = new Vector3(0f, 0f, 40f * i), Rotation = Quaternion.identity, HalfWidth = halfWidth, Length = length });
                level.BoosterSpots.Add(new Spot { Position = new Vector3(0f, 0f, 40f * i + 20f), Rotation = Quaternion.identity, HalfWidth = halfWidth, Length = length });
            }
            return level;
        }

        [Test]
        public void SameInputGivesTheSamePlan()
        {
            var a = HazardPlanner.Make(Level(), 12, 5, BoardTier.Rocketboard);
            var b = HazardPlanner.Make(Level(), 12, 5, BoardTier.Rocketboard);
            Assert.That(a.Enemies, Is.EqualTo(b.Enemies));
            Assert.That(a.Boosters, Is.EqualTo(b.Boosters));
            var c = HazardPlanner.Make(Level(), 13, 5, BoardTier.Rocketboard);
            Assert.That(a.Enemies.Select(e => e.Kind), Is.Not.EqualTo(c.Enemies.Select(e => e.Kind)));
        }

        [Test]
        public void KindsArriveGraduallyAndAllOfThemInTheEnd()
        {
            Assert.That(HazardCatalog.Enemies.Count, Is.GreaterThanOrEqualTo(12));
            for (int i = 0; i < HazardCatalog.Enemies.Count; i++) Assert.That((int)HazardCatalog.Enemies[i].Kind, Is.EqualTo(i));
            for (int i = 0; i < HazardCatalog.Boosters.Count; i++) Assert.That((int)HazardCatalog.Boosters[i].Kind, Is.EqualTo(i));
            int last = 0;
            for (int depth = 1; depth <= 8; depth++)
            {
                var seen = Enumerable.Range(0, 40).SelectMany(s => HazardPlanner.Make(Level(), s, depth, BoardTier.Skateboard).Enemies)
                    .Select(e => e.Kind).Distinct().ToList();
                Assert.That(seen.All(k => HazardCatalog.Rule(k).FromDepth <= depth), Is.True);
                Assert.That(seen.Count, Is.GreaterThanOrEqualTo(last));
                last = seen.Count;
            }
            Assert.That(last, Is.EqualTo(HazardCatalog.Enemies.Count));
        }

        [Test]
        public void NothingStandsNearTheSpawnOrOnTopOfABooster()
        {
            var level = Level();
            level.EnemySpots.Insert(0, new Spot { Position = new Vector3(0f, 0f, 15f), HalfWidth = 4f, Length = 24f });
            level.BoosterSpots.Add(new Spot { Position = new Vector3(0f, 0f, 203f), HalfWidth = 4f, Length = 24f });
            for (int seed = 0; seed < 30; seed++)
                foreach (var enemy in HazardPlanner.Make(level, seed, 8, BoardTier.Glider).Enemies)
                {
                    Assert.That(enemy.Spot.Position.z, Is.GreaterThanOrEqualTo(HazardPlanner.SpawnClearance));
                    Assert.That(enemy.Spot.Position.z, Is.Not.EqualTo(200f));
                }
        }

        [Test]
        public void EnemiesKeepTheirDistanceFromEachOther()
        {
            var level = Level(0);
            for (int i = 0; i < 60; i++) level.EnemySpots.Add(new Spot { Position = new Vector3(0f, 0f, 30f + i * 5f), HalfWidth = 4f, Length = 20f });
            var spots = HazardPlanner.Make(level, 3, 8, BoardTier.Hoverboard).Enemies.Select(e => e.Spot.Position.z).ToList();
            Assert.That(spots.Count, Is.GreaterThan(5));
            for (int i = 1; i < spots.Count; i++)
                Assert.That(spots[i] - spots[i - 1], Is.GreaterThanOrEqualTo(HazardPlanner.Spacing(BoardTier.Hoverboard)));
        }

        [Test]
        public void SpotsTooSmallStayEmpty()
        {
            var plan = HazardPlanner.Make(Level(30, 1f, 2f), 1, 8, BoardTier.Skateboard);
            Assert.That(plan.Enemies, Is.Empty);
            Assert.That(plan.Boosters.All(b => b.Kind == BoosterKind.SpeedRing), Is.True);
        }

        [Test]
        public void EmptyLevelIsFine() =>
            Assert.That(HazardPlanner.Make(new LevelInfo(), 1, 1, BoardTier.Skateboard).Enemies, Is.Empty);

        [Test]
        public void WarningsAreLongEnough()
        {
            Assert.That(HazardCatalog.Telegraph(1), Is.GreaterThanOrEqualTo(0.6f));
            Assert.That(HazardCatalog.Telegraph(8), Is.GreaterThanOrEqualTo(0.4f));
            Assert.That(HazardCatalog.Telegraph(40), Is.GreaterThanOrEqualTo(0.4f));
        }
    }
}
