using UnityEngine;

namespace GravityDebt.Hazards
{
    /// <summary>Dangers: 0 the thing that shoots, then a fixed pool of shots.</summary>
    public abstract class ShooterBrain : Brain
    {
        protected Vector3[] Velocities;
        protected float[] Ages;

        protected void MakePool(int shots, float bodyRadius, float shotRadius, Vector3 home)
        {
            Dangers = new Danger[shots + 1];
            Velocities = new Vector3[shots + 1];
            Ages = new float[shots + 1];
            Dangers[0] = new Danger { Radius = bodyRadius, Live = true, Body = true, Shown = true, Facing = Vector3.back };
            Dangers[0].Place(home);
            for (int i = 1; i <= shots; i++) Dangers[i] = new Danger { Radius = shotRadius, Shot = true, Facing = Vector3.back };
        }

        protected void Fire(Vector3 from, Vector3 velocity)
        {
            for (int i = 1; i < Dangers.Length; i++)
            {
                if (Dangers[i].Live) continue;
                Dangers[i].Place(from);
                Dangers[i].Facing = velocity;
                Dangers[i].Live = Dangers[i].Shown = true;
                Velocities[i] = velocity;
                Ages[i] = 0f;
                return;
            }
        }

        protected bool AnyFlying()
        {
            for (int i = 1; i < Dangers.Length; i++) if (Dangers[i].Live) return true;
            return false;
        }

        protected void Fly(int i, float dt, float life)
        {
            Ages[i] += dt;
            Vector3 at = Dangers[i].A + Velocities[i] * dt;
            Dangers[i].Place(at);
            // Gone before it can leave the clear road.
            if (Ages[i] > life || Mathf.Abs(at.x) > W || at.z < -1f || at.z > Run + 1f) Spend(i);
        }
    }

    public sealed class NoticeBoxBrain : ShooterBrain
    {
        const float R = 0.4f, Life = 6f, Blind = 4f;
        AttackClock attack;
        float speed, turn;

        protected override void Setup()
        {
            float side = Random.Sign();
            MakePool(2, R, 0.28f, new Vector3(side * (W - R), 0.9f, Run));
            attack = new AttackClock(Mathf.Lerp(1.8f, 1f, Depth01), Telegraph, 0.2f, 0.4f, Random.Value());
            speed = Mathf.Lerp(3.2f, 4.6f, Depth01);
            turn = Mathf.Lerp(0.9f, 1.4f, Depth01);
        }

        protected override void Tick(float dt, in Sense rider)
        {
            bool watching = rider.Present && rider.Position.z < Run - 4f && rider.Position.z > -40f;
            attack.Step(dt, watching && MayStart(rider, Run));
            Warning = attack.Warning;
            Dangers[0].Live = true;
            Vector3 mouth = Dangers[0].A + new Vector3(-Mathf.Sign(Dangers[0].A.x) * 0.5f, 0.1f, -0.6f);
            if (attack.Starts(Stage.Strike)) Fire(mouth, Vector3.back * speed);

            for (int i = 1; i < Dangers.Length; i++)
            {
                if (!Dangers[i].Live) continue;
                Vector3 to = rider.Position + Vector3.up * 0.8f - Dangers[i].A;
                // Follows from afar, but flies straight on once close, so a late swerve always works.
                if (rider.Present && to.z < -Blind)
                {
                    float limit = turn * dt * speed;
                    Vector3 wish = to.normalized * speed;
                    Velocities[i] = Vector3.MoveTowards(Velocities[i], wish, limit).normalized * speed;
                }
                Dangers[i].Facing = Velocities[i];
                Dangers[i].Roll = Mathf.Sin(Clock * 6f + i) * 20f;
                Fly(i, dt, Life);
            }
        }
    }

    public sealed class TollCasterBrain : ShooterBrain
    {
        const float R = 0.55f, Slug = 0.35f;
        AttackClock attack;
        float speed, targetX;

        protected override void Setup()
        {
            float side = Random.Sign();
            MakePool(2, R, Slug, new Vector3(side * (W - R), 0.8f, Run));
            Markers = new Marker[1];
            speed = Mathf.Lerp(8f, 11f, Depth01);
            attack = new AttackClock(0.6f, Telegraph, 0.25f, 0.8f, Random.Value());
        }

        protected override void Tick(float dt, in Sense rider)
        {
            // The slug meets the rider near the start of the lane, so that is where the warning has to be read in time.
            attack.Step(dt, rider.Present && rider.Position.z < 0f && rider.Position.z > -45f && MayStart(rider, 0f) && !AnyFlying());
            if (attack.Starts(Stage.Warn)) targetX = AimX(rider, 0f, W - Slug);
            Warning = attack.Warning;

            Dangers[0].Live = true;
            Vector3 home = Dangers[0].A;
            var target = new Vector3(targetX, Slug, 0f);
            Vector3 way = (target - new Vector3(home.x, Slug, home.z)).normalized;
            Dangers[0].Facing = attack.In(Stage.Idle) ? Vector3.back : way;
            Markers[0] = Circle(target, Slug * 2f, Warning);
            if (attack.Starts(Stage.Strike)) Fire(new Vector3(home.x, Slug, home.z) + way * (R + Slug), way * speed);
            for (int i = 1; i < Dangers.Length; i++)
            {
                if (!Dangers[i].Live) continue;
                Dangers[i].Roll -= speed / Slug * Mathf.Rad2Deg * dt;
                Fly(i, dt, 5f);
            }
        }
    }
}
