using GravityDebt.Core;
using GravityDebt.Hazards;
using NUnit.Framework;
using UnityEngine;

namespace GravityDebt.Hazards.Tests
{
    public class PassAndBoostTests
    {
        const float Dt = 0.02f;

        /// <summary>Rides past a danger that is 'side' metres off the line and counts what happens.</summary>
        static (int hits, int misses) RideBy(PassTracker pass, float side, float speed)
        {
            int hits = 0, misses = 0;
            for (float z = -10f; z < 10f; z += speed * Dt)
            {
                float gap = Mathf.Sqrt(side * side + z * z) - 0.7f;
                var result = pass.Step(gap, speed, Dt);
                if (result == PassResult.Hit) hits++;
                if (result == PassResult.NearMiss) misses++;
            }
            return (hits, misses);
        }

        [Test]
        public void OnePassGivesOneResult()
        {
            Assert.That(RideBy(new PassTracker(), 0f, 12f), Is.EqualTo((1, 0)), "straight through");
            Assert.That(RideBy(new PassTracker(), 1.2f, 12f), Is.EqualTo((0, 1)), "close by");
            Assert.That(RideBy(new PassTracker(), 3f, 12f), Is.EqualTo((0, 0)), "well clear");
            Assert.That(RideBy(new PassTracker(), 1.2f, 4f), Is.EqualTo((0, 0)), "too slow to count");
        }

        [Test]
        public void ClosenessRunsFromGrazeToOnlyJustNear()
        {
            var close = new PassTracker();
            RideBy(close, 0.75f, 12f);
            var far = new PassTracker();
            RideBy(far, 1.8f, 12f);
            Assert.That(close.Closeness, Is.LessThan(0.15f));
            Assert.That(far.Closeness, Is.GreaterThan(0.8f).And.LessThanOrEqualTo(1f));
        }

        [Test]
        public void ANewPassCanHitAgain()
        {
            var pass = new PassTracker();
            Assert.That(RideBy(pass, 0f, 10f).hits, Is.EqualTo(1));
            Assert.That(RideBy(pass, 0f, 10f).hits, Is.EqualTo(1));
        }

        [Test]
        public void DangerThatSwitchesOffNextToTheRiderCountsAsANearMiss()
        {
            var pass = new PassTracker();
            Assert.That(pass.Step(0.5f, 12f, Dt), Is.EqualTo(PassResult.None));
            Assert.That(pass.Step(float.MaxValue, 12f, Dt), Is.EqualTo(PassResult.NearMiss));
        }

        [Test]
        public void PeaceLastsThreeSecondsAfterEverySpawn()
        {
            var guard = new SpawnGuard();
            var at = Vector3.zero;
            var velocity = new Vector3(0f, 0f, 12f);
            float Ride(RiderState state = RiderState.Grounded)
            {
                float peace = 0f;
                for (int i = 0; i < 300; i++)
                {
                    at += velocity * Dt;
                    guard.Step(at, velocity, state, Dt);
                    if (guard.Active) peace += Dt;
                }
                return peace;
            }
            Assert.That(Ride(), Is.EqualTo(3f).Within(0.05f), "first spawn");
            Assert.That(Ride(), Is.EqualTo(0f), "ordinary riding");
            at += Vector3.back * 30f;
            Assert.That(Ride(), Is.EqualTo(3f).Within(0.05f), "moved");
            Ride(RiderState.Bailed);
            Assert.That(Ride(), Is.EqualTo(3f).Within(0.05f), "up after a bail on the same spot");
        }

        [Test]
        public void BoostersNeverSlowOrOvershoot()
        {
            Assert.That(BoosterLogic.Speed(5f, 5f, 18f), Is.EqualTo(18f));
            Assert.That(BoosterLogic.Speed(20f, 5f, 18f), Is.EqualTo(25f));
            Assert.That(BoosterLogic.Speed(33f, 5f, 18f), Is.EqualTo(BoosterLogic.TopLaunch));
            Assert.That(BoosterLogic.Speed(40f, 5f, 18f), Is.EqualTo(40f));
        }

        [Test]
        public void LiftComesDownWithinTheClearRoad()
        {
            for (float speed = 0.5f; speed < 45f; speed += 3f)
                for (float room = 0f; room < 40f; room += 5f)
                {
                    float lift = BoosterLogic.Lift(speed, room, 9f);
                    Assert.That(lift, Is.InRange(0f, 9f));
                    Assert.That(speed * 2f * lift / 9.81f, Is.LessThanOrEqualTo(room + 0.01f));
                }
        }

        [Test]
        public void LiftAcceptsGravityAndKeepsTheCurrentDefault()
        {
            Assert.That(BoosterLogic.Lift(8f, 18f, 9f), Is.EqualTo(BoosterLogic.Lift(8f, 18f, 9f, 9.81f)));
            foreach (float gravity in new[] { 5.5f, 9.81f, 12f })
            {
                float lift = BoosterLogic.Lift(8f, 18f, 9f, gravity);
                Assert.That(lift, Is.InRange(0f, 9f));
                Assert.That(8f * 2f * lift / gravity, Is.LessThanOrEqualTo(18.01f));
            }
        }

        [Test]
        public void AimLeansBackToTheMiddle()
        {
            Assert.That(BoosterLogic.Aim(0f, 20f).z, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(BoosterLogic.Aim(2f, 20f).x, Is.LessThan(0f));
            Assert.That(BoosterLogic.Aim(-2f, 20f).x, Is.GreaterThan(0f));
            Assert.That(BoosterLogic.Aim(3f, 1f).z, Is.GreaterThan(0.95f));
        }

        [Test]
        public void GatesCountOnlyWhenRiddenForwardThroughTheOpening()
        {
            Vector3 a = new Vector3(1f, 0f, -0.4f), b = new Vector3(1f, 0f, 0.4f);
            Assert.That(BoosterLogic.Crossed(a, b, 0f, out float x, out float y), Is.True);
            Assert.That(BoosterLogic.Fits(x, y, 0f, 1.7f, 3f), Is.True);
            Assert.That(BoosterLogic.Fits(x, y, 3f, 1.7f, 3f), Is.False);
            Assert.That(BoosterLogic.Crossed(b, a, 0f, out x, out y), Is.False);
            Assert.That(BoosterLogic.InColumn(new Vector3(0.5f, 0f, -9f), new Vector3(0.5f, 0f, 9f), Vector3.zero, 1.6f, 7f), Is.True);
            Assert.That(BoosterLogic.InColumn(new Vector3(2f, 0f, -9f), new Vector3(2f, 0f, 9f), Vector3.zero, 1.6f, 7f), Is.False);
        }

        [Test]
        public void GatesInARowGetStronger()
        {
            var chain = new GateChain();
            Assert.That(new[] { chain.Hit(0), chain.Hit(1), chain.Hit(2) }, Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(BoosterLogic.ChainFloor(3), Is.GreaterThan(BoosterLogic.ChainFloor(1)));
            chain.Hit(0);
            chain.Miss();
            Assert.That(chain.Hit(2), Is.EqualTo(1));
            chain.Hit(0);
            chain.Step(BoosterLogic.ChainWindow + 1f);
            Assert.That(chain.Hit(1), Is.EqualTo(1));
        }
    }
}
