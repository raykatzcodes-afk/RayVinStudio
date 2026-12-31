using GravityDebt.Board;
using GravityDebt.Core;
using NUnit.Framework;
using UnityEngine;

namespace GravityDebt.Board.Tests
{
    public sealed class FlipTimingTests
    {
        const float G = 9.81f;
        static readonly BoardTuning Tuning = new BoardTuning();

        static float SmallestPop => PopMath.Speed(BoardStats.Default()[StatId.PopSpeed], 0f, Tuning);

        /// <summary>Flat ground, stepped like the rider. Returns how long before landing the flip was caught, or below 0.</summary>
        static float CaughtBeforeLanding(FlipType type, float popSpeed, float dt, float doubleAt = -1f, float rush = 100f)
        {
            var clock = new FlipClock();
            clock.Start(type, false);
            float height = 0f, rising = popSpeed, time = 0f, caught = -1f;
            while (true)
            {
                time += dt;
                float drop = rising > 0f ? 1f : Tuning.FallGravity;
                float peak = height + (rising > 0f ? rising * rising / (2f * G) : 0f);
                float left = rising > 0f ? rising / G + Mathf.Sqrt(2f * peak / (G * Tuning.FallGravity))
                    : (rising + Mathf.Sqrt(rising * rising + 2f * G * Tuning.FallGravity * height)) / (G * Tuning.FallGravity);
                if (doubleAt >= 0f && time >= doubleAt)
                {
                    Assert.IsTrue(clock.TryDouble(type, left));
                    doubleAt = -1f;
                }
                rising -= G * drop * dt;
                height += rising * dt;
                if (caught < 0f && clock.Step(dt, left, rush)) caught = time;
                if (height <= 0f) return caught < 0f ? -1f : time - caught;
                Assert.Less(time, 5f);
            }
        }

        [Test]
        public void EverySingleFlipIsCaughtOnTheSmallestPop()
        {
            foreach (TrickGuide.Gesture g in TrickGuide.Gestures)
            {
                if (g.Flip == FlipType.None) continue;
                foreach (float dt in new[] { 0.01f, 0.02f, 0.0333f })
                    Assert.Greater(CaughtBeforeLanding(g.Flip, SmallestPop, dt), 0.04f, g.Flip + " with steps of " + dt);
            }
        }

        [Test]
        public void OnStandardAFlipFromThePopLandsAndALateOneDoesNot()
        {
            float rush = RideHelp.For(LandingHelp.Standard).FlipRush;
            foreach (TrickGuide.Gesture g in TrickGuide.Gestures)
                if (g.Flip != FlipType.None) Assert.Greater(CaughtBeforeLanding(g.Flip, SmallestPop, 0.02f, -1f, rush), 0f, g.Flip.ToString());
            var late = new FlipClock();
            late.Start(FlipType.Kickflip, true, 0f);
            for (float left = 0.14f; left > 0f; left -= 0.02f) late.Step(0.02f, left, rush);
            Assert.Greater(late.Remaining, 75f);
        }

        [Test]
        public void EvenAPopTooSmallForItsFlipIsCaught()
        {
            foreach (TrickGuide.Gesture g in TrickGuide.Gestures)
                if (g.Flip != FlipType.None) Assert.Greater(CaughtBeforeLanding(g.Flip, 1.9f, 0.02f), 0.02f, g.Flip.ToString());
        }

        [Test]
        public void ARepeatedFlickMakesADoubleThatLands()
        {
            foreach (FlipType f in new[] { FlipType.Kickflip, FlipType.Heelflip })
                Assert.Greater(CaughtBeforeLanding(f, SmallestPop, 0.02f, 0.2f), 0.02f, f.ToString());
            var clock = new FlipClock();
            clock.Start(FlipType.Kickflip, false, 0f);
            for (int i = 0; i < 6; i++) clock.Step(0.02f, 1f);
            float before = TrickNamer.FlipRotation(clock.Type).x * clock.Progress;
            Assert.IsTrue(clock.TryDouble(FlipType.Kickflip, 0.6f));
            Assert.AreEqual(before, TrickNamer.FlipRotation(clock.Type).x * clock.Progress, 0.5f, "The board must not jump");
            Assert.IsFalse(clock.TryDouble(FlipType.Kickflip, 0.6f));
        }

        [Test]
        public void NothingStartsThatCannotFinish()
        {
            Assert.IsFalse(FlipClock.Fits(FlipType.Kickflip, 0.15f));
            Assert.IsTrue(FlipClock.Fits(FlipType.Kickflip, 0.3f));
        }

        [Test]
        public void PopsAreHigherAndFallFaster()
        {
            float speed = PopMath.Speed(4.6f, 1f, Tuning);
            Assert.Greater(speed, 4.6f);
            Assert.Less(PopMath.AirTime(speed, G, Tuning), 2f * speed / G);
            Assert.Greater(PopMath.AirTime(speed, G, Tuning), 2f * 4.6f / G, "Gaps built for the plain pop stay reachable");
        }
    }

    public sealed class LookTests
    {
        [Test]
        public void SolidsFaceOutward()
        {
            Assert.AreEqual(1f, new FacetMesh(1).Block(Vector3.one, Vector3.one).SignedVolume(), 1e-3f);
            Assert.Greater(new FacetMesh(2).Loft(7, 10f, new Ring(0f, 1f, 1f), new Ring(1f, 1f, 1f)).SignedVolume(), 2f);
            Assert.Greater(new FacetMesh(3).Spike(Vector3.zero, Vector3.up, 0.5f).SignedVolume(), 0f);
        }

        [Test]
        public void EveryDeckShapeHasWidthAllAlong()
        {
            for (int shape = 0; shape < DeckShape.ShapeCount; shape++)
                for (float t = -1f; t <= 1f; t += 0.05f)
                    Assert.IsTrue(DeckShape.Outline(shape, t) > 0.1f && DeckShape.Outline(shape, t) <= 1.2f, shape + " at " + t);
        }

        [Test]
        public void PatternsShowBothColours()
        {
            for (int pattern = 1; pattern < DeckShape.PatternCount; pattern++)
            {
                int accent = 0, all = 0;
                for (float u = 0.02f; u < 1f; u += 0.04f)
                    for (float v = 0.01f; v < 1f; v += 0.02f) { all++; if (DeckShape.IsAccent(pattern, u, v)) accent++; }
                Assert.IsTrue(accent > all / 20 && accent < all * 19 / 20, "Pattern " + pattern + ": " + accent + " of " + all);
            }
        }
    }
}
