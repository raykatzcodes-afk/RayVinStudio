using System;
using GravityDebt.Hazards;
using NUnit.Framework;
using UnityEngine;

namespace GravityDebt.Hazards.Tests
{
    public class BrainTests
    {
        const float Dt = 0.02f;
        static readonly EnemyKind[] Kinds = (EnemyKind[])Enum.GetValues(typeof(EnemyKind));
        static readonly float[] Widths = { 0f, 1.5f, 4f };      // beyond the narrowest spot the kind accepts

        /// <summary>Riders at several speeds and lines come by one after another; look sees every step.</summary>
        static void Ride(EnemyKind kind, int depth, float extraWidth, int seed, Action<Brain, Sense> look)
        {
            var rule = HazardCatalog.Rule(kind);
            var brain = rule.NewBrain(rule.MinHalfWidth + extraWidth, Mathf.Max(rule.MinLength, 16f), depth, seed);
            foreach (float speed in new[] { 0f, 8f, 14f, 30f })
            {
                var rider = new Sense { Present = true, Position = new Vector3(speed % 3f - 1f, 0f, speed == 0f ? 3f : -45f), Velocity = new Vector3(0f, 0f, speed) };
                for (float t = 0f; t < 8f; t += Dt)
                {
                    brain.Step(Dt, rider);
                    look(brain, rider);
                    rider.Position += rider.Velocity * Dt;
                }
            }
        }

        static void Everything(EnemyKind kind, Action<Brain, Sense, string> look)
        {
            foreach (int depth in new[] { 1, 4, 8 })
                foreach (float width in Widths)
                    for (int seed = 1; seed <= 3; seed++)
                    {
                        string where = $"{kind} depth {depth} width +{width} seed {seed}";
                        Ride(kind, depth, width, seed, (b, r) => look(b, r, where));
                    }
        }

        [TestCaseSource(nameof(Kinds))]
        public void ThereIsAlwaysAClearWayPast(EnemyKind kind)
        {
            Everything(kind, (brain, rider, where) =>
            {
                float lane = HazardMath.WidestLane(brain.Dangers, brain.HalfWidth);
                if (lane < HazardMath.MinLane) Assert.Fail($"{where}: only {lane:0.00} m free");
            });
        }

        [TestCaseSource(nameof(Kinds))]
        public void NothingTurnsDangerousWithoutTheWholeWarning(EnemyKind kind)
        {
            foreach (int depth in new[] { 1, 8 })
                for (int seed = 1; seed <= 4; seed++)
                {
                    float now = 0f, warnedFor = 0f, lastWarned = -10f;
                    bool[] live = null;
                    Ride(kind, depth, 1f, seed, (brain, rider) =>
                    {
                        now += Dt;
                        if (brain.Warning > 0f)
                        {
                            warnedFor = now - lastWarned < Dt * 1.5f ? warnedFor + Dt : Dt;
                            lastWarned = now;
                        }
                        // A panel that has slid out of its frame only comes and goes at the edge.
                        if (live != null && kind != EnemyKind.Partition)
                            for (int i = 0; i < live.Length; i++)
                                if (brain.Dangers[i].Live && !live[i])
                                {
                                    Assert.That(warnedFor, Is.GreaterThanOrEqualTo((depth == 1 ? 0.6f : 0.4f) - 0.001f), $"{kind} depth {depth}");
                                    Assert.That(now - lastWarned, Is.LessThan(1.1f), "warning belongs to this strike");
                                }
                        live = Array.ConvertAll(brain.Dangers, d => d.Live);
                    });
                }
        }

        [TestCaseSource(nameof(Kinds))]
        public void NoWarningStartsInsideTheReactionTime(EnemyKind kind)
        {
            bool before = false;
            Everything(kind, (brain, rider, where) =>
            {
                bool warns = brain.Warning > 0f;
                if (warns && !before && rider.Velocity.z > 0f && brain.Markers.Length == 1 && brain.Markers[0].Level > 0f)
                {
                    float t = rider.TimeTo(brain.Markers[0].Centre.z);
                    Assert.That(t, Is.GreaterThan(brain.WarnTime), where);
                }
                before = warns;
            });
        }

        [TestCaseSource(nameof(Kinds))]
        public void StaysInsideTheSpot(EnemyKind kind)
        {
            Everything(kind, (brain, rider, where) =>
            {
                for (int i = 0; i < brain.Dangers.Length; i++)
                {
                    var d = brain.Dangers[i];
                    if (!d.Live || d.RingRadius > 0f) continue;
                    // Jaws start in the posts, one thickness outside.
                    float limit = brain.HalfWidth + 2f * d.Radius + 0.1f;
                    if (Mathf.Abs(d.A.x) > limit || Mathf.Abs(d.B.x) > limit) Assert.Fail($"{where}: x {d.A.x} {d.B.x}");
                    if (d.A.z < -2f || d.A.z > 10f) Assert.Fail($"{where}: z {d.A.z}");
                    if (float.IsNaN(d.A.x + d.A.y + d.A.z + d.B.x + d.B.y + d.B.z)) Assert.Fail(where + ": not a number");
                }
            });
        }

        [TestCaseSource(nameof(Kinds))]
        public void EveryKindIsARealThreatToSomeone(EnemyKind kind)
        {
            // Somebody who rides straight on without looking gets hit sooner or later.
            var rule = HazardCatalog.Rule(kind);
            for (int seed = 1; seed <= 12; seed++)
                foreach (float speed in new[] { 8f, 12f, 16f })
                    for (float x = -2f; x <= 2f; x += 0.5f)
                    {
                        var brain = rule.NewBrain(3f, 24f, 8, seed);
                        var rider = new Sense { Present = true, Position = new Vector3(x, 0f, -40f), Velocity = new Vector3(0f, 0f, speed) };
                        while (rider.Position.z < 14f)
                        {
                            brain.Step(Dt, rider);
                            foreach (var d in brain.Dangers) if (d.Live && HazardMath.Distance(rider.Position, d) <= 0f) return;
                            rider.Position += rider.Velocity * Dt;
                        }
                    }
            Assert.Fail(kind + " never touched anyone");
        }

        [TestCaseSource(nameof(Kinds))]
        public void SameSeedMovesTheSame(EnemyKind kind)
        {
            float Sum()
            {
                float sum = 0f;
                Ride(kind, 5, 1f, 9, (b, r) => { foreach (var d in b.Dangers) sum += d.A.x + d.B.z + d.A.y; });
                return sum;
            }
            Assert.That(Sum(), Is.EqualTo(Sum()));
        }

        [Test]
        public void StunnedEnemiesAreHarmlessForAWhile()
        {
            var brain = HazardCatalog.Rule(EnemyKind.LampBailiff).NewBrain(3f, 12f, 1, 1);
            brain.Step(Dt, default);
            Assert.That(brain.Dangers[0].Live, Is.True);
            brain.Stun(1f);
            brain.Step(Dt, default);
            Assert.That(brain.Dangers[0].Live, Is.False);
            for (float t = 0f; t < 1.1f; t += Dt) brain.Step(Dt, default);
            Assert.That(brain.Dangers[0].Live, Is.True);
        }

        [Test]
        public void ShockwaveCanBeJumped()
        {
            var ring = new Danger { A = new Vector3(0f, 0.06f, 0f), Radius = 0.2f, RingRadius = 3f, Live = true };
            Assert.That(HazardMath.Distance(new Vector3(3f, 0f, 0f), ring), Is.LessThanOrEqualTo(0f));
            Assert.That(HazardMath.Distance(new Vector3(3f, 0.4f, 0f), ring), Is.GreaterThan(0f));
            Assert.That(HazardMath.Distance(new Vector3(0f, 0f, 0f), ring), Is.GreaterThan(1f));
        }

        [Test]
        public void ClockGivesTheWholeWarningEvenWithLongSteps()
        {
            var clock = new AttackClock(0.1f, 0.6f, 0.5f, 0.2f);
            clock.Step(5f, false);
            Assert.That(clock.Stage, Is.EqualTo(Stage.Idle));
            clock.Step(5f, true);
            Assert.That(clock.Stage, Is.EqualTo(Stage.Warn));
            clock.Step(0.59f, true);
            Assert.That(clock.Stage, Is.EqualTo(Stage.Warn));
            clock.Step(0.02f, true);
            Assert.That(clock.Stage, Is.EqualTo(Stage.Strike));
        }

        [Test]
        public void SegmentDistances()
        {
            Assert.That(HazardMath.SegmentDistance(Vector3.zero, Vector3.up, new Vector3(2f, 0.5f, 0f), new Vector3(4f, 0.5f, 0f)), Is.EqualTo(2f).Within(1e-4f));
            Assert.That(HazardMath.SegmentDistance(Vector3.zero, Vector3.up, new Vector3(3f, 5f, 0f), new Vector3(3f, 5f, 0f)), Is.EqualTo(5f).Within(1e-4f));
            Assert.That(HazardMath.SegmentDistance(Vector3.zero, Vector3.up, new Vector3(-1f, 0.5f, 0f), new Vector3(1f, 0.5f, 0f)), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(HazardMath.SegmentDistance(Vector3.zero, Vector3.up, new Vector3(1f, 0f, 0f), new Vector3(1f, 1f, 0f)), Is.EqualTo(1f).Within(1e-4f));
        }
    }
}
