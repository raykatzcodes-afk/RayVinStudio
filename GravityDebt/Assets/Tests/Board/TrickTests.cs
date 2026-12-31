using GravityDebt.Board;
using NUnit.Framework;

namespace GravityDebt.Board.Tests
{
    public sealed class TrickTests
    {
        [TestCase(0f, 0)]
        [TestCase(89f, 0)]
        [TestCase(91f, 180)]
        [TestCase(-200f, 180)]
        [TestCase(350f, 360)]
        [TestCase(-540f, 540)]
        public void SpinRoundsToHalfTurns(float degrees, int expected)
            => Assert.AreEqual(expected, TrickNamer.RoundSpin(degrees));

        [Test]
        public void PlainOllie()
        {
            var c = new TrickCombo();
            c.BeginAir(true);
            c.AddAir(0.6f, 0f, false);
            c.Finish();
            Assert.AreEqual("Ollie", c.Name);
            Assert.AreEqual(TrickNamer.OllieScore, c.Score);
        }

        [Test]
        public void RollingOffAKerbIsNoTrick()
        {
            var c = new TrickCombo();
            c.BeginAir(false);
            c.AddAir(0.2f, 10f, false);
            c.Finish();
            Assert.AreEqual(0, c.PartCount);
            Assert.AreEqual(0, c.Score);
        }

        [Test]
        public void SpinAndFlipShareOneName()
        {
            var c = new TrickCombo();
            c.BeginAir(true);
            c.AddFlip(FlipType.Kickflip);
            c.AddAir(0.7f, 340f, false);
            c.Finish();
            Assert.AreEqual("360 Kickflip", c.Name);
            Assert.AreEqual(TrickNamer.SpinScore(360) + TrickNamer.FlipScore(FlipType.Kickflip) + TrickNamer.OllieScore, c.Score);
        }

        [Test]
        public void RailsJoinAirsIntoACombo()
        {
            var c = new TrickCombo();
            c.BeginAir(true);
            c.AddAir(0.4f, 0f, false);
            c.BeginGrind(GrindType.FiftyFifty);
            c.HoldGrind(1f);
            c.BeginAir(true);
            c.AddFlip(FlipType.Heelflip);
            c.AddAir(0.6f, 0f, false);
            c.Finish();
            Assert.AreEqual("Ollie + 50-50 + Heelflip", c.Name);
            Assert.AreEqual(3, c.PartCount);
            Assert.AreEqual((50 + 220 + 200) * 1.5f, c.Score, 0.6f);
        }

        [Test]
        public void ShortGrabsDoNotCount()
        {
            var c = new TrickCombo();
            c.BeginAir(true);
            c.HoldGrab(GrabType.Indy, 0.05f);
            c.Finish();
            Assert.AreEqual("Ollie", c.Name);

            c.Clear();
            c.BeginAir(true);
            c.HoldGrab(GrabType.Indy, 0.5f);
            c.HoldGrab(GrabType.None, 0.02f);
            c.Finish();
            Assert.AreEqual("Indy Grab", c.Name);
        }

        [Test]
        public void NollieLateAndManualGetTheirNames()
        {
            var c = new TrickCombo();
            c.BeginAir(true, true);
            c.AddFlip(FlipType.Kickflip);
            c.AddFlip(FlipType.Heelflip, true);
            c.BeginManual(false);
            c.HoldManual(1f);
            c.BeginAir(true, true);
            c.Finish();
            Assert.AreEqual("Nollie Kickflip to Late Heelflip + Manual + Nollie", c.Name);
            Assert.AreEqual(3, c.PartCount);
        }

        [Test]
        public void ABriefManualDoesNotCount()
        {
            var c = new TrickCombo();
            c.BeginManual(true);
            c.HoldManual(0.1f);
            c.Finish();
            Assert.AreEqual(0, c.Score);
        }

        [Test]
        public void WallRidesSplitTheAir()
        {
            var c = new TrickCombo();
            c.BeginAir(true);
            c.AddMove("Wall Ride", 180);
            c.AddFlip(FlipType.ShoveIt);
            c.Finish();
            Assert.AreEqual("Ollie + Wall Ride + Shove-it", c.Name);
        }

        [Test]
        public void EveryGrindCanBeChosen()
        {
            var seen = new System.Collections.Generic.HashSet<GrindType>();
            foreach (float across in new[] { 0f, 80f })
                foreach (bool nose in new[] { false, true })
                    foreach (float lean in new[] { -1f, 0f, 1f })
                        foreach (float toward in new[] { -1f, 0f, 1f })
                            seen.Add(TrickNamer.PickGrind(across, nose, lean, toward));
            Assert.AreEqual(System.Enum.GetValues(typeof(GrindType)).Length, seen.Count);
        }

        [Test]
        public void ClearForgetsEverything()
        {
            var c = new TrickCombo();
            c.BeginAir(true);
            c.AddFlip(FlipType.Kickflip);
            c.Clear();
            c.Finish();
            Assert.AreEqual(0, c.Score);
            Assert.AreEqual("", c.Name);
        }

        [Test]
        public void EveryFlipIsComplete()
        {
            foreach (FlipType f in System.Enum.GetValues(typeof(FlipType)))
            {
                if (f == FlipType.None) continue;
                Assert.Greater(TrickNamer.FlipDuration(f), 0f, f.ToString());
                Assert.Greater(TrickNamer.FlipScore(f), 0, f.ToString());
                Assert.Greater(TrickNamer.FlipRotation(f).magnitude, 0f, f.ToString());
            }
        }
    }
}
