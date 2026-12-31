using System.Collections.Generic;
using GravityDebt.Board;
using NUnit.Framework;
using UnityEngine;

namespace GravityDebt.Board.Tests
{
    public sealed class FlickRecognizerTests
    {
        static readonly float[] Rates = { 30f, 60f, 144f };

        static Vector2 Direction(float degreesFromUp)
        {
            float a = degreesFromUp * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        }

        static Vector2 LoadPoint(LoadSide side) => Direction(side == LoadSide.Left ? -135f : side == LoadSide.Right ? 135f : 180f);

        static Vector2 EndPoint(FlickEnd end)
            => Direction(end == FlickEnd.Ahead ? 0f : end == FlickEnd.AheadLeft ? -45f : end == FlickEnd.AheadRight ? 45f
                : end == FlickEnd.Left ? -90f : 90f);

        /// <summary>A stick, sampled at a rate, with a little noise. Collects what the recogniser says.</summary>
        sealed class Stick
        {
            public readonly FlickRecognizer Reader = new FlickRecognizer();
            public readonly List<Flick> Flicks = new List<Flick>();     // corrections already applied
            public float Time, FirstFlickAt = -1f;
            readonly float frame, noise;
            readonly System.Random random;
            Vector2 at;
            bool airborne;

            public Stick(float rate, float noise = 0f, int seed = 1)
            { frame = 1f / rate; this.noise = noise; random = new System.Random(seed); Time = (float)random.NextDouble() * frame; }

            public Stick Air(bool on) { airborne = on; return this; }

            public Stick Move(Vector2 to, float seconds)
            {
                Vector2 from = at;
                float start = Time;
                for (; Time < start + seconds; Time += frame) Sample(Vector2.Lerp(from, to, (Time - start) / seconds));
                at = to;
                return this;
            }

            public Stick Hold(float seconds) => Move(at, seconds);

            void Sample(Vector2 p)
            {
                p += new Vector2((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f) * 2f * noise;
                if (!Reader.Feed(Vector2.ClampMagnitude(p, 1f), Time, airborne, out Flick f)) return;
                if (f.Refines)
                {
                    Assert.Greater(Flicks.Count, 0, "A correction without a flick");
                    Flick old = Flicks[Flicks.Count - 1];
                    Flicks[Flicks.Count - 1] = new Flick(old.Strength, f.Flip, old.Nollie);
                }
                else
                {
                    Flicks.Add(f);
                    if (FirstFlickAt < 0f) FirstFlickAt = Time;
                }
            }
        }

        [Test]
        public void EveryGestureIsReadAtEveryFrameRateWithNoise()
        {
            foreach (TrickGuide.Gesture g in TrickGuide.Gestures)
                foreach (float rate in Rates)
                    foreach (bool nollie in new[] { false, true })
                        foreach (bool goofy in new[] { false, true })
                            foreach (float travel in new[] { 0.04f, 0.09f, 0.2f })
                                for (int seed = 0; seed < 6; seed++)
                                {
                                    Vector2 from = LoadPoint(g.Load), to = EndPoint(g.End);
                                    if (nollie) { from.y = -from.y; to.y = -to.y; }
                                    if (goofy) { from.x = -from.x; to.x = -to.x; }
                                    var s = new Stick(rate, 0.05f, seed * 31 + 7);
                                    s.Reader.Goofy = goofy;
                                    s.Hold(0.1f).Move(from, 0.06f).Hold(0.2f).Move(to, travel).Hold(0.12f).Move(Vector2.zero, 0.05f).Hold(0.2f);
                                    string what = $"{TrickNamer.FlipName(g.Flip)} at {rate} Hz, nollie {nollie}, goofy {goofy}, {travel} s, seed {seed}";
                                    Assert.AreEqual(1, s.Flicks.Count, what);
                                    Assert.AreEqual(g.Flip, s.Flicks[0].Flip, what);
                                    Assert.AreEqual(nollie, s.Flicks[0].Nollie, what);
                                    Assert.IsTrue(s.Flicks[0].IsPop, what);
                                }
        }

        [Test]
        public void GesturesAreUnique()
        {
            var sticks = new HashSet<string>();
            var keys = new HashSet<string>();
            var flips = new HashSet<FlipType>();
            foreach (TrickGuide.Gesture g in TrickGuide.Gestures)
            {
                Assert.IsTrue(sticks.Add(g.Load + " " + g.End), g.Flip.ToString());
                Assert.IsTrue(keys.Add(g.KeyX + " " + g.KeyY + " " + g.Scoop), g.Flip.ToString());
                Assert.IsTrue(flips.Add(g.Flip), g.Flip.ToString());
            }
            foreach (TrickGuide.Entry e in TrickGuide.All)
                Assert.IsFalse(string.IsNullOrEmpty(e.Name) || string.IsNullOrEmpty(e.Gamepad) || string.IsNullOrEmpty(e.Keyboard));
        }

        [Test]
        public void PopsOnTheSampleThatReachesTheEdge()
        {
            var r = new FlickRecognizer();
            for (int i = 0; i < 12; i++) Assert.IsFalse(r.Feed(Vector2.down, i / 60f, false, out _));
            Assert.IsFalse(r.Feed(Vector2.up * 0.3f, 12 / 60f, false, out _));
            Assert.IsTrue(r.Feed(Vector2.up * 0.85f, 13 / 60f, false, out Flick flick));
            Assert.IsTrue(flick.IsPop);
        }

        [Test]
        public void ATurningFlickIsCorrectedShortlyAfter()
        {
            var r = new FlickRecognizer();
            float t = 0f;
            for (; t < 0.2f; t += 0.01f) r.Feed(Vector2.down, t, false, out _);
            Assert.IsTrue(r.Feed(Direction(-85f), t, false, out Flick first));
            Assert.AreEqual(FlipType.ShoveIt, first.Flip);
            Assert.IsTrue(r.Feed(Direction(-50f), t + 0.03f, false, out Flick second));
            Assert.IsTrue(second.Refines);
            Assert.AreEqual(FlipType.Kickflip, second.Flip);
            Assert.IsFalse(r.Feed(Direction(0f), t + 0.2f, false, out _), "Too late to change anything");
        }

        [Test]
        public void SlowFlicksStillPopButLower()
        {
            foreach (float rate in Rates)
            {
                Stick fast = new Stick(rate).Move(Vector2.down, 0.05f).Hold(0.2f).Move(Vector2.up, 0.05f).Hold(0.1f);
                Stick slow = new Stick(rate).Move(Vector2.down, 0.05f).Hold(0.2f).Move(Vector2.up, 0.5f).Hold(0.1f);
                Assert.AreEqual(1, slow.Flicks.Count);
                Assert.Less(slow.Flicks[0].Strength, fast.Flicks[0].Strength);
                Assert.Greater(slow.Flicks[0].Strength, 0f);
            }
        }

        [Test]
        public void LettingGoOfALoadIsNoFlick()
            => Assert.AreEqual(0, new Stick(60f, 0.05f).Move(Vector2.down, 0.05f).Hold(0.3f).Move(Vector2.zero, 0.04f).Hold(0.5f).Flicks.Count);

        [Test]
        public void ReloadingStraightAfterAnOllieIsNotANollie()
        {
            foreach (float rate in Rates)
            {
                Stick s = new Stick(rate).Move(Vector2.down, 0.05f).Hold(0.2f).Move(Vector2.up, 0.05f).Hold(0.3f)
                    .Move(Vector2.down, 0.05f).Hold(0.2f);
                Assert.AreEqual(1, s.Flicks.Count);
                s.Move(EndPoint(FlickEnd.AheadLeft), 0.06f).Hold(0.1f);
                Assert.AreEqual(2, s.Flicks.Count);
                Assert.AreEqual(FlipType.Kickflip, s.Flicks[1].Flip);
                Assert.IsFalse(s.Flicks[1].Nollie);
            }
        }

        [Test]
        public void FlicksInTheAirNeedNoLoadAndRepeat()
        {
            foreach (float rate in Rates)
            {
                Vector2 left = EndPoint(FlickEnd.AheadLeft);
                Stick s = new Stick(rate).Air(true).Move(left, 0.05f).Hold(0.06f).Move(Vector2.zero, 0.06f).Move(left, 0.06f).Hold(0.1f);
                Assert.AreEqual(2, s.Flicks.Count);
                foreach (Flick f in s.Flicks) { Assert.AreEqual(FlipType.Kickflip, f.Flip); Assert.IsFalse(f.IsPop); }
            }
            Assert.AreEqual(0, new Stick(60f).Move(EndPoint(FlickEnd.Left), 0.05f).Hold(0.2f).Flicks.Count, "On the ground a load comes first");
        }

        [Test]
        public void SlightStickIsAManualAndPassingThroughIsNot()
        {
            foreach (float rate in Rates)
            {
                Stick s = new Stick(rate, 0.03f).Move(Vector2.down * 0.4f, 0.04f).Hold(0.25f);
                Assert.AreEqual(-1, s.Reader.Manual);
                s.Move(Vector2.down, 0.05f).Hold(0.15f);
                Assert.AreEqual(-1, s.Reader.Manual, "Loading a pop keeps the manual up");
                Assert.AreEqual(0, s.Flicks.Count);
                s.Move(Vector2.up, 0.06f).Hold(0.05f);
                Assert.AreEqual(1, s.Flicks.Count);
                Assert.AreEqual(1, new Stick(rate, 0.03f).Move(Vector2.up * 0.4f, 0.04f).Hold(0.25f).Reader.Manual);
                Assert.AreEqual(0, new Stick(rate).Move(Vector2.down, 0.06f).Hold(0.3f).Reader.Manual);
            }
        }

        [Test]
        public void SensitivityChangesHowFarAFlickMustGo()
        {
            foreach (float sensitivity in new[] { 0.5f, 1.5f })
            {
                var s = new Stick(60f);
                s.Reader.Sensitivity = sensitivity;
                s.Move(Vector2.down, 0.05f).Hold(0.2f).Move(Vector2.up * 0.72f, 0.05f).Hold(0.1f);
                Assert.AreEqual(sensitivity > 1f ? 1 : 0, s.Flicks.Count);
            }
        }
    }

    public sealed class KeyboardFlicksTests
    {
        static readonly float[] Rates = { 30f, 60f, 144f };

        [Test]
        public void EveryGestureWorksWithOrWithoutHoldingTheArrowsLonger()
        {
            foreach (TrickGuide.Gesture g in TrickGuide.Gestures)
                foreach (float rate in Rates)
                    foreach (bool nollie in new[] { false, true })
                        foreach (float early in new[] { -0.05f, 0f, 0.04f })   // arrows let go after, with or before Space
                        {
                            var k = new KeyboardFlicks();
                            int count = 0;
                            Flick got = default;
                            for (float t = 0f; t < 0.6f; t += 1f / rate)
                            {
                                bool arrows = t > 0.1f && t < 0.3f - early;
                                if (!k.Feed(arrows ? g.KeyX : 0, arrows ? g.KeyY : 0, t > 0.05f && t < 0.3f, nollie, g.Scoop, t > 0.32f, t, out Flick f)) continue;
                                count++;
                                got = f;
                            }
                            string what = $"{TrickNamer.FlipName(g.Flip)} at {rate} Hz, early {early}";
                            Assert.AreEqual(1, count, what);
                            Assert.AreEqual(g.Flip, got.Flip, what);
                            Assert.AreEqual(nollie, got.Nollie, what);
                        }
        }

        [Test]
        public void HoldingSpaceLongerPopsHigher()
        {
            float Pop(float hold)
            {
                var k = new KeyboardFlicks();
                k.Feed(0, 0, true, false, false, false, 0f, out _);
                Assert.IsTrue(k.Feed(0, 0, false, false, false, false, hold, out Flick f));
                return f.Strength;
            }
            Assert.Greater(Pop(0.02f), 0f);
            Assert.Greater(Pop(1f), Pop(0.02f));
            Assert.AreEqual(1f, Pop(1f), 1e-4f);
        }

        [Test]
        public void ArrowTapsFlipInTheAirAndLongPressesAreManuals()
        {
            var k = new KeyboardFlicks();
            Assert.IsTrue(k.Feed(-1, 0, false, false, false, true, 1f, out Flick f));
            Assert.AreEqual(FlipType.Kickflip, f.Flip);
            Assert.IsFalse(k.Feed(0, 0, false, false, false, true, 1.05f, out _));
            Assert.IsTrue(k.Feed(-1, 0, false, false, false, true, 1.1f, out f) || f.Flip == FlipType.None);

            k = new KeyboardFlicks();
            Assert.IsFalse(k.Feed(0, -1, false, false, false, true, 1f, out _));
            Assert.IsTrue(k.Feed(0, 0, false, false, false, true, 1.08f, out f));
            Assert.AreEqual(FlipType.ShoveIt, f.Flip);

            k = new KeyboardFlicks();
            for (float t = 1f; t < 1.4f; t += 0.02f) Assert.IsFalse(k.Feed(0, -1, false, false, false, false, t, out _));
            Assert.AreEqual(-1, k.Manual);
            Assert.IsFalse(k.Feed(0, 0, false, false, false, false, 1.5f, out _));
            Assert.AreEqual(0, k.Manual);
        }

        [Test]
        public void LettingGoOfADiagonalOneKeyAtATimeIsNotAnotherFlip()
        {
            var k = new KeyboardFlicks();
            Assert.IsTrue(k.Feed(-1, -1, false, false, false, true, 1f, out Flick f));
            Assert.AreEqual(FlipType.VarialKickflip, f.Flip);
            Assert.IsFalse(k.Feed(-1, 0, false, false, false, true, 1.15f, out _));
            Assert.IsFalse(k.Feed(0, 0, false, false, false, true, 1.17f, out _));
        }
    }
}
