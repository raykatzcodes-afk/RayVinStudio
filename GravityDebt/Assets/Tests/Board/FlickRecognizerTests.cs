using GravityDebt.Board;
using NUnit.Framework;
using UnityEngine;

namespace GravityDebt.Board.Tests
{
    public sealed class FlickRecognizerTests
    {
        const float Frame = 1f / 60f;

        /// <summary>Loads, crosses the middle over some time, then holds the end direction.</summary>
        static bool Run(Vector2 end, float travelTime, out Flick flick, float loadTime = 0.25f)
        {
            var r = new FlickRecognizer();
            for (float t = 0f; t < loadTime; t += Frame) Assert.IsFalse(r.Feed(Vector2.down, t, out _));
            Assert.IsTrue(r.Loaded);
            for (float t = 0f; t < travelTime; t += Frame)
                if (r.Feed(Vector2.Lerp(Vector2.down * 0.5f, end * 0.6f, t / travelTime), loadTime + t, out flick)) return true;
            for (float t = 0f; t < 0.5f; t += Frame)
                if (r.Feed(end, loadTime + travelTime + t, out flick)) return true;
            flick = default;
            return false;
        }

        static Vector2 Direction(float degreesFromUp)
        {
            float a = degreesFromUp * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        }

        [TestCase(0f, FlipType.None)]
        [TestCase(-45f, FlipType.Kickflip)]
        [TestCase(45f, FlipType.Heelflip)]
        [TestCase(-90f, FlipType.ShoveIt)]
        [TestCase(90f, FlipType.FrontsideShoveIt)]
        [TestCase(-125f, FlipType.VarialKickflip)]
        [TestCase(125f, FlipType.VarialHeelflip)]
        public void EndDirectionPicksTheFlip(float angle, FlipType expected)
        {
            Assert.IsTrue(Run(Direction(angle), 0.03f, out Flick flick));
            Assert.AreEqual(expected, flick.Flip);
        }

        [Test]
        public void QuickerFlicksAreStronger()
        {
            Assert.IsTrue(Run(Vector2.up, 0.02f, out Flick fast));
            Assert.IsTrue(Run(Vector2.up, 0.2f, out Flick slow));
            Assert.Greater(fast.Strength, slow.Strength);
            Assert.LessOrEqual(fast.Strength, 1f);
            Assert.Greater(slow.Strength, 0f);
        }

        [Test]
        public void SlowReturnDoesNotPop() => Assert.IsFalse(Run(Vector2.up, 0.6f, out _));

        [Test]
        public void NothingHappensWithoutLoading()
        {
            var r = new FlickRecognizer();
            for (float t = 0f; t < 0.5f; t += Frame) Assert.IsFalse(r.Feed(Vector2.up, t, out _));
        }

        [Test]
        public void OneFlickPerLoad()
        {
            var r = new FlickRecognizer();
            float t = 0f;
            for (; t < 0.2f; t += Frame) r.Feed(Vector2.down, t, out _);
            int count = 0;
            for (; t < 1f; t += Frame) if (r.Feed(Vector2.up, t, out _)) count++;
            Assert.AreEqual(1, count);
        }

        [Test]
        public void HoldingSpaceLongerPopsHigher()
        {
            float tap = FlickRecognizer.FromKeyboard(0.05f, Vector2.zero).Strength;
            float hold = FlickRecognizer.FromKeyboard(1f, Vector2.zero).Strength;
            Assert.Greater(tap, 0f);
            Assert.Greater(hold, tap);
            Assert.AreEqual(1f, hold, 1e-4f);
        }

        [Test]
        public void ArrowsPickFlips()
        {
            Assert.AreEqual(FlipType.Kickflip, FlickRecognizer.KeyboardFlip(Vector2.left));
            Assert.AreEqual(FlipType.Heelflip, FlickRecognizer.KeyboardFlip(Vector2.right));
            Assert.AreEqual(FlipType.ShoveIt, FlickRecognizer.KeyboardFlip(Vector2.down));
            Assert.AreEqual(FlipType.None, FlickRecognizer.KeyboardFlip(Vector2.up));
            Assert.AreEqual(FlipType.VarialKickflip, FlickRecognizer.KeyboardFlip(new Vector2(-0.7f, -0.7f)));
        }
    }
}
