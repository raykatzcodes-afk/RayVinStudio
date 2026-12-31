using GravityDebt.Board;
using NUnit.Framework;
using UnityEngine;

namespace GravityDebt.Board.Tests
{
    public sealed class GlideModelTests
    {
        const float G = 9.81f;
        static readonly GlideSettings Settings = new GlideSettings();

        static Vector3 Accelerate(Vector3 v, float steer = 0f, float pitch = 0f)
            => GlideModel.Acceleration(v, steer, pitch, 0.8f, G, Settings);

        [Test]
        public void LiftGrowsWithSpeedAndStopsAtItsShareOfGravity()
        {
            Assert.AreEqual(Vector3.zero, Accelerate(Vector3.zero));
            Assert.Less(Accelerate(Vector3.forward * 4f).y, Accelerate(Vector3.forward * 9f).y);
            Assert.AreEqual(0.8f * G, Accelerate(Vector3.forward * 30f).y, 1e-3f);
        }

        [Test]
        public void SteeringPushesSideways()
        {
            Assert.Greater(Accelerate(Vector3.forward * 12f, 1f).x, 0f);
            Assert.Less(Accelerate(Vector3.forward * 12f, -1f).x, 0f);
        }

        [Test]
        public void NeverAddsEnergy()
        {
            foreach (float steer in new[] { -1f, 0f, 1f })
                foreach (float pitch in new[] { -1f, 0f, 1f })
                {
                    var v = new Vector3(3f, -6f, 11f);
                    Assert.Less(Vector3.Dot(Accelerate(v, steer, pitch), v), 0f);
                }
        }

        [Test]
        public void PullingUpLiftsMoreThanDiving()
            => Assert.Greater(Accelerate(Vector3.forward * 12f, 0f, -1f).y, Accelerate(Vector3.forward * 12f, 0f, 1f).y);

        [Test]
        public void FallingStraightDownIsSafe()
        {
            Vector3 a = Accelerate(Vector3.down * 15f, 1f, -1f);
            Assert.IsFalse(float.IsNaN(a.x) || float.IsNaN(a.y) || float.IsNaN(a.z));
        }
    }

    public sealed class RailMathTests
    {
        static readonly Vector3[] Corner = { Vector3.zero, new Vector3(4f, 0f, 0f), new Vector3(4f, 0f, 3f) };

        [Test]
        public void LengthAddsSegments() => Assert.AreEqual(7f, RailMath.Length(Corner), 1e-4f);

        [Test]
        public void ClosestPointInsideASegment()
        {
            Assert.IsTrue(RailMath.Closest(Corner, new Vector3(1f, 2f, 0f), out RailPoint p));
            Assert.AreEqual(1f, p.Along, 1e-4f);
            Assert.AreEqual(2f, p.Separation, 1e-4f);
            Assert.AreEqual(1f, p.Tangent.x, 1e-4f);
        }

        [Test]
        public void ClosestPointOnTheSecondSegment()
        {
            Assert.IsTrue(RailMath.Closest(Corner, new Vector3(5f, 0f, 2f), out RailPoint p));
            Assert.AreEqual(6f, p.Along, 1e-4f);
            Assert.AreEqual(1f, p.Tangent.z, 1e-4f);
        }

        [Test]
        public void ClosestPointClampsToTheEnds()
        {
            Assert.IsTrue(RailMath.Closest(Corner, new Vector3(-3f, 0f, 0f), out RailPoint p));
            Assert.AreEqual(0f, p.Along, 1e-4f);
            Assert.AreEqual(3f, p.Separation, 1e-4f);
        }

        [Test]
        public void PointAtMatchesClosest()
        {
            Assert.IsTrue(RailMath.PointAt(Corner, 5.5f, out Vector3 point, out Vector3 tangent));
            Assert.AreEqual(0f, Vector3.Distance(point, new Vector3(4f, 0f, 1.5f)), 1e-4f);
            Assert.AreEqual(1f, tangent.z, 1e-4f);
            Assert.IsTrue(RailMath.PointAt(Corner, 99f, out point, out _));
            Assert.AreEqual(0f, Vector3.Distance(point, Corner[2]), 1e-4f);
        }

        [Test]
        public void CornersAreRoundedAndPiecesJoin()
        {
            float worst = 0f;
            Vector3 last = RailMath.SmoothTangent(Corner, 0f, 0.4f);
            for (float s = 0.05f; s <= RailMath.Length(Corner); s += 0.05f)
            {
                Vector3 now = RailMath.SmoothTangent(Corner, s, 0.4f);
                worst = Mathf.Max(worst, Vector3.Angle(last, now));
                last = now;
            }
            Assert.Less(worst, 20f, "a right angle must not be taken in one step");
            var next = new[] { new Vector3(0f, 0f, 9f), new Vector3(0f, 0f, 5.2f) };
            Assert.IsTrue(RailMath.ContinuesFrom(next, new Vector3(0f, 0f, 5f), Vector3.forward, 0.7f, out float along, out int way));
            Assert.AreEqual(3.8f, along, 1e-3f);
            Assert.AreEqual(-1, way);
            Assert.IsFalse(RailMath.ContinuesFrom(next, new Vector3(0f, 0f, 5f), Vector3.back, 0.7f, out _, out _));
        }

        [Test]
        public void UnusableLinesAreRejected()
        {
            Assert.IsFalse(RailMath.Closest(null, Vector3.zero, out _));
            Assert.IsFalse(RailMath.Closest(new Vector3[0], Vector3.zero, out _));
            Assert.IsFalse(RailMath.Closest(new[] { Vector3.one, Vector3.one }, Vector3.zero, out _));
            Assert.IsFalse(RailMath.PointAt(new[] { Vector3.one }, 1f, out _, out _));
        }
    }
}
