using GravityDebt.Board;
using GravityDebt.Core;
using NUnit.Framework;

namespace GravityDebt.Board.Tests
{
    public sealed class LandingJudgeTests
    {
        static readonly LandingLimits Limits = new LandingLimits();

        static LandingVerdict Judge(LandingInput landing, float tolerance = 40f) => LandingJudge.Judge(landing, tolerance, Limits);

        [Test]
        public void StraightLandingIsPerfect()
        {
            LandingVerdict v = Judge(new LandingInput { ImpactSpeed = 4f });
            Assert.AreEqual(LandingGrade.Clean, v.Grade);
            Assert.AreEqual(1f, v.Cleanliness, 1e-4f);
        }

        [Test]
        public void ErrorsPastToleranceBail()
        {
            Assert.AreEqual(LandingGrade.Bail, Judge(new LandingInput { SurfaceAngle = 41f }).Grade);
            Assert.AreEqual(LandingGrade.Bail, Judge(new LandingInput { HeadingAngle = 90f }).Grade);
            Assert.AreEqual(LandingGrade.Bail, Judge(new LandingInput { FlipRemaining = 180f }).Grade);
            Assert.AreEqual(LandingGrade.Bail, Judge(new LandingInput { ImpactSpeed = 30f }).Grade);
        }

        [Test]
        public void NearlyMissedLandingIsSketchy()
        {
            LandingVerdict v = Judge(new LandingInput { SurfaceAngle = 35f });
            Assert.AreEqual(LandingGrade.Sketchy, v.Grade);
            Assert.Less(v.Cleanliness, 0.5f);
        }

        [Test]
        public void MoreToleranceSavesALanding()
        {
            var landing = new LandingInput { SurfaceAngle = 45f };
            Assert.AreEqual(LandingGrade.Bail, Judge(landing, 40f).Grade);
            Assert.AreNotEqual(LandingGrade.Bail, Judge(landing, 60f).Grade);
        }

        [Test]
        public void StrictStillBailsWhereRelaxedForgives()
        {
            var bad = new[]
            {
                new LandingInput { SurfaceAngle = 45f }, new LandingInput { HeadingAngle = 80f },
                new LandingInput { FlipRemaining = 120f }, new LandingInput { ImpactSpeed = 20f }
            };
            foreach (LandingInput landing in bad)
            {
                Assert.AreEqual(LandingGrade.Bail, LandingJudge.Judge(landing, 40f, RideHelp.For(LandingHelp.Strict).Landing).Grade);
                Assert.AreNotEqual(LandingGrade.Bail, LandingJudge.Judge(landing, 40f, RideHelp.For(LandingHelp.Relaxed).Landing).Grade);
            }
        }

        [Test]
        public void TrulyWrongLandingsBailEvenWhenRelaxed()
        {
            LandingLimits relaxed = RideHelp.For(LandingHelp.Relaxed).Landing;
            Assert.AreEqual(LandingGrade.Bail, LandingJudge.Judge(new LandingInput { SurfaceAngle = 100f }, 40f, relaxed).Grade);
            Assert.AreEqual(LandingGrade.Bail, LandingJudge.Judge(new LandingInput { FlipRemaining = 300f }, 40f, relaxed).Grade);
            Assert.AreEqual(LandingGrade.Bail, LandingJudge.Judge(new LandingInput { ImpactSpeed = 32f }, 40f, relaxed).Grade);
            Assert.AreNotEqual(LandingGrade.Bail, LandingJudge.Judge(new LandingInput { HeadingAngle = 90f }, 40f, relaxed).Grade);
        }

        [Test]
        public void TheStandardRideCanFall()
        {
            RideHelp standard = RideHelp.For(LandingHelp.Standard);
            Assert.IsTrue(standard.GrabBails && standard.FallsOffBalance && !standard.RefusesLateFlips);
            foreach (var bad in new[] { new LandingInput { HeadingAngle = 80f }, new LandingInput { FlipRemaining = 90f }, new LandingInput { SurfaceAngle = 55f } })
                Assert.AreEqual(LandingGrade.Bail, LandingJudge.Judge(bad, 40f, standard.Landing).Grade);
            foreach (var fair in new[] { new LandingInput { HeadingAngle = 35f }, new LandingInput { FlipRemaining = 30f }, new LandingInput { SurfaceAngle = 25f } })
                Assert.AreNotEqual(LandingGrade.Bail, LandingJudge.Judge(fair, 40f, standard.Landing).Grade);
        }

        [Test]
        public void HoldingAGrabIsNeverClean()
            => Assert.AreEqual(LandingGrade.Sketchy, Judge(new LandingInput { HoldingGrab = true }).Grade);

        [TestCase(0f, 0f)]
        [TestCase(180f, 0f)]
        [TestCase(-170f, 10f)]
        [TestCase(90f, 90f)]
        [TestCase(100f, 80f)]
        [TestCase(370f, 10f)]
        public void HeadingFoldsBackwardsOntoForwards(float angle, float expected)
            => Assert.AreEqual(expected, LandingJudge.FoldHeading(angle), 1e-3f);
    }
}
