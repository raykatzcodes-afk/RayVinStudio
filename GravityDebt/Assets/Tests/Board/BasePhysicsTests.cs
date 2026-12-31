using GravityDebt.Core;
using NUnit.Framework;

namespace GravityDebt.Board.Tests
{
    /// <summary>The numbers behind the base, worked out without the engine. FeelMeasureTests checks the same ones in the real game.</summary>
    public sealed class BasePhysicsTests
    {
        static readonly BasePhysics Real = BasePhysics.Real();
        static float Gravity => 9.81f * Real.Tuning.GravityScale;
        static float Pop(float strength) => PopMath.Speed(Real.Stats[StatId.PopSpeed], strength, Real.Tuning);

        /// <summary>Flat ground, stepped like the rider: legs first, then flight. Seconds between the catch and the wheels touching.</summary>
        static float Spare(FlipType type, float strength, float dt, float rush)
        {
            var clock = new FlipClock();
            clock.Start(type, false, FlipClock.StartDelay, Real.Tuning.FlipTime);
            float air = PopMath.AirTime(Pop(strength), Gravity, Real.Tuning);
            for (float time = dt; time < air; time += dt)
                if (clock.Step(dt, air - time, rush)) return air - time;
            return -1f;
        }

        [Test]
        public void TheOrdinaryOllie()
        {
            Assert.That(PopMath.Height(Pop(1f), Gravity, Real.Tuning), Is.InRange(0.36f, 0.38f));
            Assert.That(PopMath.AirTime(Pop(1f), Gravity, Real.Tuning), Is.InRange(0.58f, 0.60f));
            Assert.That(Gravity, Is.InRange(10.4f, 11f));
            Assert.AreEqual(1f, Real.Tuning.FallGravity, "up and down alike");
        }

        [Test]
        public void EverySingleFlipCanLandEvenOffTheWeakestFlick([Values(LandingHelp.Relaxed, LandingHelp.Standard)] LandingHelp help)
        {
            float rush = RideHelp.For(help).FlipRush;
            foreach (TrickGuide.Gesture g in TrickGuide.Gestures)
                foreach (float dt in new[] { 1f / 120f, 1f / 60f })
                    if (g.Flip != FlipType.None) Assert.Greater(Spare(g.Flip, 0f, dt, rush), 0.02f, g.Flip + " in steps of " + dt);
        }

        [Test]
        public void EverySingleFlipCanLandOnStrictWithAnOrdinaryPop()
        {
            foreach (TrickGuide.Gesture g in TrickGuide.Gestures)
                if (g.Flip != FlipType.None) Assert.Greater(Spare(g.Flip, 1f, 1f / 120f, RideHelp.For(LandingHelp.Strict).FlipRush), 0.02f, g.Flip.ToString());
        }

        [Test]
        public void SpeedAndAccuracyOfAFlickBothShapeThePop()
        {
            float best = PopMath.Strength(new Flick(1f, FlipType.None), Real.Tuning);
            float slow = PopMath.Strength(new Flick(0.5f, FlipType.None), Real.Tuning);
            float stray = PopMath.Strength(new Flick(1f, FlipType.None, false, false, 0f), Real.Tuning);
            Assert.AreEqual(1f, best);
            Assert.Less(slow, best);
            Assert.Less(stray, best);
            Assert.AreEqual(1f, PopMath.Strength(new Flick(1f, FlipType.None, false, false, 0f), BasePhysics.Arcade().Tuning), "Arcade never looked at accuracy");
        }

        [Test]
        public void NothingOnIsExactlyTheBase()
        {
            var on = new RideModifiers();
            on.Set(RideModifiers.Upgrades(BoardStats.Default()));
            RideNumbers got = on.Resolve(Real);
            foreach (StatId s in System.Enum.GetValues(typeof(StatId))) Assert.AreEqual(Real.Stats[s], got[s], 0f, s.ToString());
            Assert.AreEqual(1f, got.Gravity);
        }
    }
}
