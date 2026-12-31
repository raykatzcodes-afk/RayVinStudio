using UnityEngine;

namespace GravityDebt.Hazards
{
    // Enemies that strike a marked place after a warning.

    public sealed class LeadWeightBrain : Brain
    {
        const float R = 0.6f;
        AttackClock attack;
        float lane, side;

        protected override void Setup()
        {
            Dangers = new[] { new Danger { Radius = R, Body = true, Facing = Vector3.back } };
            Markers = new Marker[1];
            float speed = Mathf.Lerp(3.5f, 6f, Depth01);
            attack = new AttackClock(0.4f, Telegraph, Run / speed, 0.5f, Random.Value());
            lane = Mathf.Min(W * 0.5f, W - R);
            side = Random.Sign();
        }

        protected override void Tick(float dt, in Sense rider)
        {
            attack.Step(dt, MayStart(rider, -1f, Run + 1f));
            if (attack.Starts(Stage.Warn)) side = -side;
            Warning = attack.Warning;
            float p = attack.Progress, x = side * lane;
            Markers[0] = Strip(x, 0f, Run, R, Warning);

            ref var weight = ref Dangers[0];
            weight.Live = attack.In(Stage.Strike);
            weight.Shown = !attack.In(Stage.Idle);
            float z = attack.In(Stage.Warn) ? Run : attack.In(Stage.Strike) ? Run * (1f - p) : 0f;
            float y = attack.In(Stage.Warn) ? Mathf.Lerp(-R, R, Smooth(p * 2f)) : attack.In(Stage.Recover) ? Mathf.Lerp(R, -R * 1.5f, p) : R;
            weight.Place(new Vector3(x, y, z));
            weight.Roll = -(z - Run) / R * Mathf.Rad2Deg;
        }
    }

    public sealed class StampPressBrain : Brain
    {
        const float High = 3.6f;
        AttackClock attack;
        float r, x;

        protected override void Setup()
        {
            r = Mathf.Min(1.05f, W - 0.9f);
            Dangers = new[] { new Danger { Radius = r, Body = true, Shown = true, Facing = Vector3.back } };
            Markers = new Marker[1];
            attack = new AttackClock(Mathf.Lerp(0.9f, 0.4f, Depth01), Telegraph, 0.7f, 0.6f, Random.Value());
            x = Random.Sign() * (W - r);
        }

        protected override void Tick(float dt, in Sense rider)
        {
            attack.Step(dt, MayStart(rider, Mid));
            if (attack.Starts(Stage.Warn))
            {
                // The middle only when there is still room on both sides.
                int options = W - r >= 1.7f ? 3 : 2;
                int pick = Random.Index(options);
                x = pick == 2 ? 0f : (pick == 0 ? -1f : 1f) * (W - r);
            }
            Warning = attack.Warning;
            float p = attack.Progress, low = r * 0.8f, y = High;
            if (attack.In(Stage.Warn)) y = High + 0.7f * Smooth(p);
            else if (attack.In(Stage.Strike)) y = Mathf.Lerp(High + 0.7f, low, Mathf.Clamp01(p * 6f));
            else if (attack.In(Stage.Recover)) y = Mathf.Lerp(low, High, Smooth(p));
            Dangers[0].Live = attack.In(Stage.Strike);
            float current = attack.In(Stage.Warn) ? Mathf.Lerp(Dangers[0].A.x, x, 0.25f) : x;
            Dangers[0].Place(new Vector3(dt <= 0f ? x : current, y, Mid));
            Markers[0] = Circle(new Vector3(x, 0f, Mid), r, Warning);
        }
    }

    /// <summary>Dangers: the low and the high beam. They shoot out from one post and stop short of the other.</summary>
    public sealed class TallyGateBrain : Brain
    {
        const float R = 0.09f;
        AttackClock attack;
        float side, cover;

        protected override void Setup()
        {
            Dangers = new[] { new Danger { Radius = R }, new Danger { Radius = R } };
            Markers = new Marker[1];
            attack = new AttackClock(0.35f, Telegraph, 1.5f, 0.15f, Random.Value());
            cover = 2f * W - Mathf.Max(1.9f, W * Mathf.Lerp(1f, 0.75f, Depth01));
            side = Random.Sign();
        }

        protected override void Tick(float dt, in Sense rider)
        {
            attack.Step(dt, MayStart(rider, Mid));
            if (attack.Starts(Stage.Warn)) side = -side;
            Warning = attack.Warning;
            bool on = attack.In(Stage.Strike);
            float reach = on ? cover * Mathf.Clamp01(0.1f + attack.Progress * 4f) : 0f;
            for (int i = 0; i < 2; i++)
            {
                ref var beam = ref Dangers[i];
                beam.Live = beam.Shown = on;
                float y = i == 0 ? 0.5f : 1.15f;
                beam.A = new Vector3(side * W, y, Mid);
                beam.B = new Vector3(side * (W - Mathf.Max(0f, reach - R)), y, Mid);
            }
            Markers[0] = new Marker
            {
                Centre = new Vector3(side * (W - cover * 0.5f), 0f, Mid), HalfX = cover * 0.5f, HalfZ = 0.35f, Level = Warning
            };
        }
    }

    /// <summary>Two or three mines. Only one can be alight at a time, so there is always a way round.</summary>
    public sealed class InterestMineBrain : Brain
    {
        const float Blast = 0.3f, Rest = 3f;
        AttackClock[] fuses;
        Vector3[] places;
        float reach;

        protected override void Setup()
        {
            int count = W > 3f && Run >= 7f ? 3 : 2;
            Dangers = new Danger[count];
            Markers = new Marker[count];
            fuses = new AttackClock[count];
            places = new Vector3[count];
            float x = W * 0.45f, side = Random.Sign();
            reach = Mathf.Min(1.5f, x + W - 1.65f);
            for (int i = 0; i < count; i++)
            {
                places[i] = new Vector3(side * x, 0f, Run * i / (count - 1));
                side = -side;
                fuses[i] = new AttackClock(0.2f, Telegraph, Blast, Rest);
                Dangers[i].Facing = Vector3.back;
            }
        }

        protected override void Tick(float dt, in Sense rider)
        {
            Warning = 0f;
            for (int i = 0; i < fuses.Length; i++)
            {
                bool quiet = true;
                for (int j = 0; j < fuses.Length; j++)
                    if (j != i && (fuses[j].In(Stage.Warn) || fuses[j].In(Stage.Strike))) quiet = false;
                fuses[i].Step(dt, quiet && Ambush(rider, places[i].z, 0f, 0.15f));

                ref var mine = ref Dangers[i];
                bool burst = fuses[i].In(Stage.Strike), rest = fuses[i].In(Stage.Recover);
                mine.Live = burst;
                mine.Body = !burst && !rest;
                mine.Shown = !rest || fuses[i].Progress > 0.8f;
                mine.Radius = burst ? reach : 0.45f;
                float beat = fuses[i].Warning;
                mine.Place(places[i] + new Vector3(0f, burst ? 0.5f : 0.4f + 0.35f * beat, 0f));
                mine.Roll = beat * 540f;
                Markers[i] = Circle(places[i], reach, beat);
                Warning = Mathf.Max(Warning, beat);
            }
        }
    }

    public sealed class LedgerHoundBrain : Brain
    {
        const float R = 0.45f;
        AttackClock attack;
        Vector3 home, target;

        protected override void Setup()
        {
            Dangers = new[] { new Danger { Radius = R, Body = true, Shown = true, Facing = Vector3.back } };
            Markers = new Marker[1];
            attack = new AttackClock(0.4f, Telegraph, 0.5f, 1.8f);
            home = new Vector3(Random.Sign() * (W - R), R, Run);
            target = new Vector3(0f, R, Mid);
        }

        protected override void Tick(float dt, in Sense rider)
        {
            attack.Step(dt, Ambush(rider, Mid, 0.1f, 0.2f));
            if (attack.Starts(Stage.Warn)) target.x = AimX(rider, Mid, W - R);
            Warning = attack.Warning;
            Markers[0] = Circle(target, R * 1.5f, Warning);

            ref var hound = ref Dangers[0];
            hound.Live = attack.In(Stage.Strike);
            float p = attack.Progress;
            Vector3 at = home;
            if (attack.In(Stage.Strike))
            {
                // Lands early in the strike and holds the spot while the rider goes by.
                float leap = Mathf.Clamp01(p * 2.5f);
                at = Vector3.Lerp(home, target, leap) + Vector3.up * (4f * leap * (1f - leap));
            }
            else if (attack.In(Stage.Recover)) at = Vector3.Lerp(target, home, Smooth((p - 0.4f) / 0.6f));
            hound.Facing = attack.In(Stage.Recover) && p > 0.4f ? home - target : attack.In(Stage.Strike) ? target - home : Vector3.back;
            hound.Place(at);
        }
    }

    public sealed class PaperKiteBrain : Brain
    {
        const float R = 0.45f, High = 5.2f, Low = 0.9f;
        AttackClock attack;
        float targetX;

        protected override void Setup()
        {
            Dangers = new[] { new Danger { Radius = R, Body = true, Shown = true, Facing = Vector3.back } };
            Markers = new Marker[1];
            attack = new AttackClock(0.4f, Telegraph, 1f, 1.6f);
        }

        protected override void Tick(float dt, in Sense rider)
        {
            attack.Step(dt, Ambush(rider, Mid, 0.35f, 0.25f));
            if (attack.Starts(Stage.Warn)) targetX = AimX(rider, Mid, W - R);
            Warning = attack.Warning;
            Markers[0] = Strip(targetX, 0f, Run, R, Warning);

            ref var kite = ref Dangers[0];
            float p = attack.Progress;
            kite.Live = attack.In(Stage.Strike);
            Vector3 perch = new Vector3(Mathf.Sin(Clock) * 0.6f, High + 0.2f * Mathf.Sin(Clock * 2f), Run);
            Vector3 at = perch;
            if (attack.In(Stage.Warn)) at = Vector3.Lerp(perch, new Vector3(targetX, High, Run), Smooth(p));
            else if (attack.In(Stage.Strike))
            {
                float swing = 2f * p - 1f;
                at = new Vector3(targetX, Low + (High - Low) * swing * swing, Run * (1f - p));
            }
            else if (attack.In(Stage.Recover)) at = Vector3.Lerp(new Vector3(targetX, High, 0f), perch, Smooth(p));
            kite.Facing = attack.In(Stage.Strike) ? new Vector3(0f, (2f * p - 1f) * 1.2f, -1f) : Vector3.back;
            kite.Place(at);
        }
    }

    /// <summary>Dangers: 0 the safe, 1 the shockwave.</summary>
    public sealed class StompingSafeBrain : Brain
    {
        const float R = 0.7f, Air = 0.45f, WaveSpeed = 6f, Strike = 1.5f;
        AttackClock attack;
        Vector3 home;
        float maxWave;

        protected override void Setup()
        {
            Dangers = new[]
            {
                new Danger { Radius = R, Body = true, Shown = true, Facing = Vector3.back },
                new Danger { Radius = 0.2f }
            };
            Markers = new Marker[1];
            maxWave = Mathf.Min((Strike - Air) * WaveSpeed, W + 1.5f);
            attack = new AttackClock(Mathf.Lerp(1.2f, 0.7f, Depth01), Telegraph, Strike, 0.3f, Random.Value());
            home = new Vector3(Random.Sign() * (W - R), R, Mid);
        }

        protected override void Tick(float dt, in Sense rider)
        {
            attack.Step(dt, MayStart(rider, Mid - maxWave, Mid + maxWave));
            Warning = attack.Warning;
            float t = attack.In(Stage.Strike) ? attack.Progress * Strike : 0f;
            float hop = Mathf.Clamp01(t / Air), wave = (t - Air) * WaveSpeed;
            Dangers[0].Live = true;
            Dangers[0].Place(home + Vector3.up * (6f * hop * (1f - hop)));
            ref var ring = ref Dangers[1];
            ring.Live = ring.Shown = wave > R && wave < maxWave;
            ring.RingRadius = Mathf.Max(0.01f, wave);
            ring.Place(new Vector3(home.x, 0.06f, home.z));
            Markers[0] = Circle(home, maxWave, Warning);
        }
    }

    public sealed class RepoClampBrain : Brain
    {
        const float R = 0.38f, Door = 2f;
        AttackClock attack;
        float centre;

        protected override void Setup()
        {
            Dangers = new[] { new Danger { Radius = R, Shown = true }, new Danger { Radius = R, Shown = true } };
            Markers = new Marker[2];
            attack = new AttackClock(Mathf.Lerp(1f, 0.5f, Depth01), Telegraph, 1.1f, 0.5f, Random.Value());
        }

        protected override void Tick(float dt, in Sense rider)
        {
            attack.Step(dt, MayStart(rider, Mid));
            if (attack.Starts(Stage.Warn)) centre = Random.Range(-1f, 1f) * (W - Door * 0.5f);
            Warning = attack.Warning;
            float p = attack.Progress, shut = 0f;
            if (attack.In(Stage.Strike)) shut = Mathf.Clamp01(p * 7f);
            else if (attack.In(Stage.Recover)) shut = 1f - Smooth(p);
            Jaw(0, -1f, W + centre - Door * 0.5f, shut);
            Jaw(1, 1f, W - centre - Door * 0.5f, shut);
        }

        void Jaw(int index, float side, float length, float shut)
        {
            ref var jaw = ref Dangers[index];
            float tip = Mathf.Max(0f, length * shut - R);
            jaw.Live = attack.In(Stage.Strike) && length > 2f * R;
            jaw.A = new Vector3(side * (W + R), 0.65f, Mid);
            jaw.B = new Vector3(side * (W - Mathf.Max(0f, tip)), 0.65f, Mid);
            Markers[index] = new Marker
            {
                Centre = new Vector3(side * (W - length * 0.5f), 0f, Mid), HalfX = length * 0.5f, HalfZ = R,
                Level = length > 2f * R ? Warning : 0f
            };
        }
    }
}
