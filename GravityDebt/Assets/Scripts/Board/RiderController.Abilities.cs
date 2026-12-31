using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>Upgraded moves, and everything the world may do to the rider.</summary>
    public sealed partial class RiderController
    {
        float immuneTime, dashTime, shieldWait;
        bool doublePopUsed, dashUsed;
        bool wallRiding;
        Vector3 wallNormal;
        float wallTime, wallCooldown;

        bool Dashing => dashTime > 0f;
        /// <summary>True while the next enemy hit would be absorbed.</summary>
        public bool ShieldUp => stats.Has(Ability.Shield) && shieldWait <= 0f;

        /// <summary>Runs on every placement. The shield keeps recharging through a bail; only Respawn refills it.</summary>
        void ResetAbilities()
        {
            immuneTime = Tuning.SpawnImmunity;
            dashTime = wallTime = wallCooldown = 0f;
            doublePopUsed = dashUsed = wallRiding = false;
        }

        void StepTimers(float dt)
        {
            immuneTime -= dt;
            dashTime -= dt;
            shieldWait -= dt;
            wallCooldown -= dt;
        }

        // ---- From outside --------------------------------------------------------------------------------------------

        public void Launch(Vector3 direction, float speed)
        {
            if (state == RiderState.Bailed || direction.sqrMagnitude < 1e-6f || speed <= 0f) return;
            direction.Normalize();
            float along = Vector3.Dot(velocity, direction);
            if (along >= speed) return;
            Vector3 surface = state == RiderState.Grounded ? groundNormal : Vector3.up;
            bool lifts = Vector3.Dot(direction, surface) > 0.3f;
            if (state == RiderState.Grinding && !lifts)
            {
                // Along the rail as far as the rail allows.
                Vector3 travel = velocity.normalized;
                grindSpeed = Mathf.Max(grindSpeed, speed * Mathf.Max(0f, Vector3.Dot(direction, travel)));
                velocity = travel * grindSpeed;
                return;
            }
            velocity += direction * (speed - along);
            velocity = Vector3.ClampMagnitude(velocity, Tuning.MaxSpeed);
            wallRiding = false;
            if (state == RiderState.Grinding) LeaveRail(Vector3.zero);
            else if (state == RiderState.Grounded && lifts)
            {
                groundNormal = Vector3.up;      // a booster on a wall is not a quarter pipe
                LeaveGround();
            }
            else if (lifts) doublePopUsed = dashUsed = false;
            body.linearVelocity = velocity;
        }

        public bool TakeHit(Vector3 knockback)
        {
            if (state == RiderState.Bailed || immuneTime > 0f || Dashing || !input.Listening) return false;
            immuneTime = Tuning.HitImmunity;
            if (ShieldUp)
            {
                shieldWait = Tuning.ShieldRecharge;
                visual.BreakShield();
                return false;
            }
            int before = epoch;
            Bail();
            if (epoch == before)    // nobody respawned us from the bail event
            {
                velocity = Vector3.ClampMagnitude(knockback, Tuning.MaxSpeed);
                body.linearVelocity = velocity;
            }
            return true;
        }

        public void SetRideKind(RideKind newKind)
        {
            kind = newKind;
            feel = SurfaceFeel.For(newKind);
            visual.SetRideKind(newKind);
        }

        public void SetStyle(BoardStyle style) => visual.SetStyle(style);

        // ---- In the air ----------------------------------------------------------------------------------------------

        void TryDoublePop()
        {
            if (doublePopUsed || !stats.Has(Ability.DoublePop) || airTime < 0.12f) return;
            doublePopUsed = true;
            velocity.y = Mathf.Max(velocity.y, 0f) + PopMath.Speed(stats[StatId.PopSpeed], 1f, Tuning) * Tuning.DoublePopShare;
            popped = true;
            vertAir = false;
            PredictLanding(out _);      // there is time for more flips now
            visual.Pop(false);
            GameEvents.RaiseTrickStarted("Double Pop");
        }

        void TryDash()
        {
            if (dashUsed || wallRiding || !stats.Has(Ability.AirDash)) return;
            dashUsed = true;
            dashTime = Tuning.DashImmunity;
            Vector3 course = Vector3.ProjectOnPlane(velocity, Vector3.up);
            Vector3 direction = course.sqrMagnitude > 1f ? course.normalized
                : Vector3.ProjectOnPlane(Nose * facing, Vector3.up).normalized;
            velocity += direction * Tuning.DashSpeed;
            velocity.y = Mathf.Max(velocity.y, 1.2f);
            visual.Dash();
            GameEvents.RaiseTrickStarted("Air Dash");
        }

        void Slam(float impact)
        {
            if (!stats.Has(Ability.SlamWave) || impact < Tuning.SlamImpact || state == RiderState.Bailed) return;
            float radius = Mathf.Clamp(2.5f + (impact - Tuning.SlamImpact) * 0.5f, 2.5f, 7f);
            visual.Slam(radius);
            GameEvents.RaiseSlamLanded(body.position, radius);
        }

        // ---- Wall rides ----------------------------------------------------------------------------------------------

        bool TryWallRide(Vector3 normal)
        {
            if (wallRiding) return true;
            if (!stats.Has(Ability.WallRide) || state != RiderState.Airborne || wallCooldown > 0f || Mathf.Abs(normal.y) > 0.25f)
                return false;
            Vector3 flat = Vector3.ProjectOnPlane(normal, Vector3.up).normalized;
            Vector3 along = Vector3.ProjectOnPlane(velocity, flat);
            if (Vector3.ProjectOnPlane(along, Vector3.up).magnitude < Tuning.WallRideMinSpeed) return false;
            if (flip.Active) FinishFlip();
            wallRiding = true;
            wallNormal = flat;
            wallTime = Tuning.WallRideTime;
            along.y = Mathf.Clamp(along.y, -0.5f, 4f);
            velocity = along;
            body.linearVelocity = velocity;
            heldGrab = GrabType.None;
            combo.AddMove("Wall Ride", 180);
            GameEvents.RaiseTrickStarted("Wall Ride");
            return true;
        }

        /// <returns>True while the wall holds the rider, so the normal air step is skipped.</returns>
        bool StepWallRide(float dt)
        {
            wallTime -= dt;
            bool wall = Physics.Raycast(body.position + wallNormal * 0.4f + Vector3.up * 0.2f, -wallNormal, out RaycastHit hit, 1.2f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Vector3 along = Vector3.ProjectOnPlane(velocity, wallNormal);
            bool floor = touching && touchNormal.y > 0.5f;
            if (!wall || floor || wallTime <= 0f || Vector3.ProjectOnPlane(along, Vector3.up).magnitude < 2f)
            {
                EndWallRide(1.2f);
                return false;
            }
            wallNormal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
            along += Gravity * (Tuning.WallRideGravity * dt);
            velocity = along - wallNormal * Mathf.Clamp((hit.distance - 0.42f) * 10f, -2f, 3f);

            Vector3 up = Vector3.Slerp(wallNormal, Vector3.up, 0.2f);
            Vector3 nose = Vector3.ProjectOnPlane(along * facing, up);
            if (Vector3.Dot(nose, Nose) < 0f) nose = -nose;
            rotation = Quaternion.RotateTowards(rotation, Quaternion.LookRotation(nose, up), 700f * dt);
            return true;
        }

        void JumpOffWall(Flick flick)
        {
            EndWallRide(4f);
            velocity.y = Mathf.Max(velocity.y, 0f) + PopMath.Speed(stats[StatId.PopSpeed], flick.Strength, Tuning);
            popped = true;
            visual.Pop(flick.Nollie);
            if (flick.Flip != FlipType.None) flip.Start(flick.Flip, false);
            GameEvents.RaiseTrickStarted(TrickNamer.PopName(flick.Flip, flick.Nollie));
        }

        void EndWallRide(float push)
        {
            wallRiding = false;
            wallCooldown = 0.4f;
            groundCooldown = 0.15f;
            groundNormal = Vector3.up;
            doublePopUsed = dashUsed = false;
            velocity = Vector3.ProjectOnPlane(velocity, wallNormal) + wallNormal * push;
        }
    }
}
