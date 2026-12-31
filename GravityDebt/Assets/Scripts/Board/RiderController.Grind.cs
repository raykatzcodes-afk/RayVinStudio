using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    public sealed partial class RiderController
    {
        GrindRail rail;
        GrindType grindType;
        float railAlong, railLength, grindSpeed, grindTime, railCooldown, balance, wobbleSeed;
        int railDirection = 1;
        int grindFacing = 1;    // nose or tail first when the grind began; leaving a slide turns back to it
        int slideSide = 1;      // which side of the rail the nose points to in a slide
        Vector3 grindDrive;     // velocity plus the pull that holds us on the line

        void ResetGrind()
        {
            rail = null;
            railAlong = railLength = grindSpeed = grindTime = railCooldown = balance = 0f;
            railDirection = grindFacing = slideSide = 1;
            grindDrive = Vector3.zero;
        }

        bool TryStartGrind()
        {
            railCooldown -= Time.fixedDeltaTime;
            if (railCooldown > 0f || flip.Remaining > help.RailFlipLimit || wallRiding) return false;

            IReadOnlyList<GrindRail> rails = GrindRail.Active;
            Vector3 foot = body.position;
            GrindRail bestRail = null;
            RailPoint best = default;
            float bestSeparation = float.MaxValue;
            for (int i = 0; i < rails.Count; i++)
            {
                if (rails[i] == null || !RailMath.Closest(rails[i].Points, foot, out RailPoint p)) continue;
                if (p.Separation >= bestSeparation || p.Separation > 1f) continue;
                Vector3 offset = foot - p.Point;
                if (offset.y < -Tuning.RailSnapBelow || offset.y > Tuning.RailSnapAbove) continue;
                offset.y = 0f;
                if (offset.magnitude > Tuning.RailSnapRadius) continue;
                float alongSpeed = Mathf.Abs(Vector3.Dot(velocity, p.Tangent));
                // Measured against the rail, so a sloping one does not cut an ollie short.
                if (velocity.y - p.Tangent.y * Vector3.Dot(velocity, p.Tangent) > Tuning.RailMaxRise) continue;
                if (alongSpeed < Mathf.Max(1f, 0.35f * velocity.magnitude)) continue;
                bestRail = rails[i];
                best = p;
                bestSeparation = p.Separation;
            }
            if (bestRail == null) return false;

            rail = bestRail;
            railLength = RailMath.Length(rail.Points);
            railAlong = best.Along;
            float signed = Vector3.Dot(velocity, best.Tangent);
            railDirection = signed >= 0f ? 1 : -1;
            // Already at the far end: nothing left to grind.
            if (railDirection > 0 ? railLength - railAlong < 0.2f : railAlong < 0.2f) { rail = null; return false; }

            if (flip.Active) FinishFlip();
            queued = FlipType.None;
            Vector3 travel = best.Tangent * railDirection;
            grindSpeed = Mathf.Abs(signed);
            grindTime = 0f;
            Vector3 right = Vector3.Cross(Vector3.up, travel).normalized;
            float from = Vector3.Dot(foot - best.Point - (velocity - travel * Vector3.Dot(velocity, travel)) * 0.1f, right);
            balance = Mathf.Clamp(Vector3.Dot(foot - best.Point, right) * 0.3f, -0.15f, 0.15f);
            wobbleSeed = Random.value * 10f;

            float across = LandingJudge.FoldHeading(Vector3.Angle(Nose, travel));
            bool noseOver = Vector3.Dot(Nose * (Vector3.Dot(Nose, travel) >= 0f ? 1f : -1f), right) * from < 0f;
            grindType = TrickNamer.PickGrind(across, noseOver, command.Lean, command.Steer * (from >= 0f ? 1f : -1f));
            facing = grindFacing = Vector3.Dot(Nose, travel) >= 0f ? 1 : -1;
            // Decided once: asking again on every step let the board swap ends at bends in the rail.
            float lean = Vector3.Dot(Nose, right);
            slideSide = Mathf.Abs(lean) > 0.1f ? (lean > 0f ? 1 : -1) : from >= 0f ? -1 : 1;

            state = RiderState.Grinding;
            heldGrab = GrabType.None;
            spinRate = 0f;
            velocity = travel * grindSpeed;
            grindDrive = velocity;
            vertAir = false;
            combo.BeginGrind(grindType);
            visual.Land(2f);
            RaiseTrickStarted(TrickNamer.GrindName(grindType));
            return true;
        }

        void StepGrind(float dt)
        {
            if (rail == null || railLength <= 0f)
            {
                LeaveRail(Vector3.zero);
                return;
            }
            Vector3 tangent = RailMath.SmoothTangent(rail.Points, railAlong, Tuning.RailCorner);
            Vector3 travel = tangent * railDirection;
            if (command.WantsPop)
            {
                float pop = PopMath.Speed(ride[StatId.PopSpeed], PopMath.Strength(command.Flick, Tuning), Tuning);
                Vector3 right = Vector3.Cross(Vector3.up, travel).normalized;
                velocity = travel * grindSpeed;
                LeaveRail(right * (command.Steer * 2.5f), command.Flick);
                PushOff(Vector3.up, pop);
                GameEvents.RaisePopped();
                return;
            }

            grindTime += dt;
            combo.HoldGrind(dt);
            grindSpeed += Vector3.Dot(Gravity, travel) * dt;
            grindSpeed -= ride[StatId.GrindFriction] * dt;
            if (stats.Has(Ability.GrindRush))
            {
                if (grindSpeed < ride[StatId.TopSpeed] * 1.4f) grindSpeed += Tuning.GrindRushAcceleration * dt;
                fuel = Mathf.Min(1f, fuel + 0.4f * dt);
            }
            velocity = travel * grindSpeed;
            ApplyBoost(travel, dt);
            grindSpeed = Mathf.Min(Vector3.Dot(velocity, travel), Tuning.MaxSpeed);
            railAlong += railDirection * grindSpeed * dt;

            bool ended = (railAlong <= 0f || railAlong >= railLength) && !FollowNextRail(travel);
            if (ended || grindSpeed < Tuning.RailMinSpeed)
            {
                Vector3 side = Vector3.Cross(Vector3.up, travel).normalized;
                Vector3 nudge = ended ? Vector3.up * 0.4f : side * (balance >= 0f ? 1f : -1f);
                velocity = travel * Mathf.Max(0f, grindSpeed);
                LeaveRail(nudge);
                return;
            }

            RailMath.PointAt(rail.Points, railAlong, out Vector3 point, out _);
            tangent = RailMath.SmoothTangent(rail.Points, railAlong, Tuning.RailCorner);
            travel = tangent * railDirection;
            velocity = travel * grindSpeed;
            Vector3 target = point + Vector3.up * Tuning.RailRideHeight;
            Vector3 miss = target - velocity * dt - body.position;
            if (miss.magnitude > 1.3f)      // something solid is in the way
            {
                LeaveRail(Vector3.zero);
                return;
            }
            grindDrive = velocity + miss * 12f;

            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, travel);
            up = up.sqrMagnitude > 1e-4f ? up.normalized : Up;
            Vector3 nose = GrindNose(up, travel) * (TrickNamer.IsSlide(grindType) ? slideSide : grindFacing);
            rotation = Quaternion.RotateTowards(rotation, Quaternion.LookRotation(nose, up), 540f * dt);

            StepBalance(travel, dt);
        }

        /// <summary>Rails are laid piece by piece. Where the next one starts at the end of this one, the grind goes on.</summary>
        bool FollowNextRail(Vector3 travel)
        {
            float past = railAlong <= 0f ? -railAlong : railAlong - railLength;
            RailMath.PointAt(rail.Points, railAlong <= 0f ? 0f : railLength, out Vector3 end, out _);
            IReadOnlyList<GrindRail> rails = GrindRail.Active;
            for (int i = 0; i < rails.Count; i++)
            {
                if (rails[i] == null || !RailMath.ContinuesFrom(rails[i].Points, end, travel, Tuning.RailJoint, out float along, out int direction)) continue;
                rail = rails[i];
                railLength = RailMath.Length(rail.Points);
                railDirection = direction;
                railAlong = Mathf.Clamp(along + direction * past, 0.001f, railLength - 0.001f);
                return true;
            }
            return false;
        }

        Vector3 GrindNose(Vector3 up, Vector3 travel)
        {
            if (TrickNamer.IsSlide(grindType)) return Vector3.Cross(up, travel);
            float skew = grindType == GrindType.Crooked ? 18f : grindType == GrindType.Smith ? 10f
                : grindType == GrindType.Feeble ? -12f : 0f;
            return Quaternion.AngleAxis(skew, up) * travel;
        }

        /// <summary>
        /// Bends a falling path toward a rail that runs the rider's way. It only closes the sideways gap, fades with
        /// distance and lets go the moment the player steers away, so rails help without grabbing.
        /// </summary>
        void PullTowardRail(float dt)
        {
            if (railCooldown > 0f || velocity.y > 0.5f || wallRiding) return;
            IReadOnlyList<GrindRail> rails = GrindRail.Active;
            Vector3 best = Vector3.zero;
            float nearest = Tuning.RailPullRadius;
            for (int i = 0; i < rails.Count; i++)
            {
                if (rails[i] == null || !RailMath.Closest(rails[i].Points, body.position + velocity * 0.1f, out RailPoint p)) continue;
                Vector3 gap = p.Point - (body.position + velocity * 0.1f);
                if (gap.y > 0.3f || gap.y < -1.6f) continue;
                Vector3 flatTangent = Vector3.ProjectOnPlane(p.Tangent, Vector3.up).normalized;
                Vector3 course = Vector3.ProjectOnPlane(velocity, Vector3.up);
                if (course.magnitude < 2f || Mathf.Abs(Vector3.Dot(course.normalized, flatTangent)) < 0.6f) continue;
                Vector3 side = Vector3.ProjectOnPlane(new Vector3(gap.x, 0f, gap.z), flatTangent);
                // Past an end the closest point is behind or ahead, not beside.
                if (new Vector3(gap.x, 0f, gap.z).magnitude - side.magnitude > 0.3f || side.magnitude >= nearest) continue;
                nearest = side.magnitude;
                best = side;
            }
            if (nearest >= Tuning.RailPullRadius || nearest < 0.02f) return;
            Vector3 direction = best / nearest;
            Vector3 right = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(velocity, Vector3.up)).normalized;
            if (command.Steer * Vector3.Dot(right, direction) < -0.3f) return;
            float wanted = Mathf.Min(nearest * 6f, 3f);
            float closing = Vector3.Dot(velocity, direction);
            float most = Tuning.RailPull * (1f - 0.5f * nearest / Tuning.RailPullRadius) * dt;
            velocity += direction * Mathf.Clamp(wanted - closing, -most, most);
        }

        void StepBalance(Vector3 travel, float dt)
        {
            if (!input.Listening) return;   // nobody is steering, so nobody should fall
            float instability = (Tuning.BalanceInstability + Tuning.BalanceInstabilityGrowth * grindTime) * help.Wobble;
            float wobble = (Mathf.PerlinNoise(wobbleSeed, grindTime * 1.5f) - 0.5f) * 0.8f * help.Wobble;
            balance += (balance * instability + wobble + command.Steer * Tuning.BalanceControl) * dt;
            if (Mathf.Abs(balance) < 1f) return;
            if (help.FallsOffBalance) { Bail(); return; }
            lineCleanliness = Mathf.Min(lineCleanliness, 0.5f);
            LeaveRail(Vector3.Cross(Vector3.up, travel).normalized * (1.6f * Mathf.Sign(balance)));
        }

        /// <param name="flick">The flick that popped off, or default when rolling off.</param>
        void LeaveRail(Vector3 extra, Flick flick = default)
        {
            rail = null;
            float slope = velocity.y;
            velocity += extra;
            groundNormal = Vector3.up;
            BeginAir(flick.IsPop, flick);   // rolling off leaves a moment for a late pop, like any edge
            if (flick.IsPop) takeoffFall = Mathf.Min(0f, slope);
            if (TrickNamer.IsSlide(grindType)) straightenTo = grindFacing;
            railCooldown = Tuning.RailCooldown;
        }
    }
}
