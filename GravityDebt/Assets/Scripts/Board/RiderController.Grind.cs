using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    public sealed partial class RiderController
    {
        GrindRail rail;
        GrindType grindType;
        float railAlong, railLength, grindSpeed, grindTime, railCooldown, balance, wobbleSeed, grindPitch;
        int railDirection = 1;
        Vector3 grindDrive;     // velocity plus the pull that holds us on the line

        void ResetGrind()
        {
            rail = null;
            railAlong = railLength = grindSpeed = grindTime = railCooldown = balance = grindPitch = 0f;
            railDirection = 1;
            grindDrive = Vector3.zero;
        }

        bool TryStartGrind()
        {
            railCooldown -= Time.fixedDeltaTime;
            if (railCooldown > 0f || velocity.y > Tuning.RailMaxRise || FlipRemaining > 100f) return false;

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
                if (offset.y < -0.3f || offset.y > Tuning.RailSnapRadius) continue;
                offset.y = 0f;
                if (offset.magnitude > Tuning.RailSnapRadius) continue;
                float alongSpeed = Mathf.Abs(Vector3.Dot(velocity, p.Tangent));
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

            if (flip != FlipType.None) FinishFlip();
            Vector3 travel = best.Tangent * railDirection;
            grindSpeed = Mathf.Abs(signed);
            grindTime = 0f;
            Vector3 right = Vector3.Cross(Vector3.up, travel).normalized;
            balance = Mathf.Clamp(Vector3.Dot(foot - best.Point, right) * 0.4f, -0.2f, 0.2f);
            wobbleSeed = Random.value * 10f;

            float across = LandingJudge.FoldHeading(Vector3.Angle(Nose, travel));
            if (across > 40f) grindType = GrindType.Boardslide;
            else if (command.Lean > 0.5f) grindType = GrindType.Nosegrind;
            else if (command.Lean < -0.5f) grindType = GrindType.FiveO;
            else grindType = GrindType.FiftyFifty;
            grindPitch = grindType == GrindType.Nosegrind ? 1f : grindType == GrindType.FiveO ? -1f : 0f;
            facing = Vector3.Dot(Nose, travel) >= 0f ? 1 : -1;

            state = RiderState.Grinding;
            heldGrab = GrabType.None;
            vertAir = false;
            spinRate = 0f;
            velocity = travel * grindSpeed;
            grindDrive = velocity;
            combo.BeginGrind(grindType);
            GameEvents.RaiseTrickStarted(TrickNamer.GrindName(grindType));
            return true;
        }

        void StepGrind(float dt)
        {
            if (rail == null || !RailMath.PointAt(rail.Points, railAlong, out _, out Vector3 tangent))
            {
                LeaveRail(Vector3.zero, false);
                return;
            }
            Vector3 travel = tangent * railDirection;
            if (command.HasFlick && command.Flick.Strength > 0f)
            {
                float pop = stats[StatId.PopSpeed] * Mathf.Lerp(Tuning.MinPop, 1f, command.Flick.Strength);
                Vector3 right = Vector3.Cross(Vector3.up, travel).normalized;
                FlipType type = command.Flick.Flip;
                velocity = travel * grindSpeed;
                LeaveRail(Vector3.up * pop + right * (command.Steer * 2f), true);
                if (type != FlipType.None) StartFlip(type);
                return;
            }

            grindTime += dt;
            combo.HoldGrind(dt);
            grindSpeed += Vector3.Dot(Gravity, travel) * dt;
            grindSpeed -= stats[StatId.GrindFriction] * dt;
            velocity = travel * grindSpeed;
            ApplyBoost(travel, dt);
            grindSpeed = Mathf.Min(Vector3.Dot(velocity, travel), Tuning.MaxSpeed);
            railAlong += railDirection * grindSpeed * dt;

            bool ended = railAlong <= 0f || railAlong >= railLength;
            if (ended || grindSpeed < Tuning.RailMinSpeed)
            {
                Vector3 side = Vector3.Cross(Vector3.up, travel).normalized;
                Vector3 nudge = ended ? Vector3.up * 0.4f : side * (balance >= 0f ? 1f : -1f);
                velocity = travel * Mathf.Max(0f, grindSpeed);
                LeaveRail(nudge, false);
                return;
            }

            RailMath.PointAt(rail.Points, railAlong, out Vector3 point, out tangent);
            travel = tangent * railDirection;
            velocity = travel * grindSpeed;
            Vector3 target = point + Vector3.up * Tuning.RailRideHeight;
            Vector3 miss = target - velocity * dt - body.position;
            if (miss.magnitude > 1.3f)      // something solid is in the way
            {
                LeaveRail(Vector3.zero, false);
                return;
            }
            grindDrive = velocity + miss * 12f;

            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, travel);
            up = up.sqrMagnitude > 1e-4f ? up.normalized : Up;
            Vector3 nose = grindType == GrindType.Boardslide ? Vector3.Cross(up, travel) : travel;
            if (Vector3.Dot(nose, Nose) < 0f) nose = -nose;
            rotation = Quaternion.RotateTowards(rotation, Quaternion.LookRotation(nose, up), 540f * dt);

            StepBalance(dt);
        }

        void StepBalance(float dt)
        {
            if (!input.Listening) return;   // nobody is steering, so nobody should fall
            float instability = Tuning.BalanceInstability + Tuning.BalanceInstabilityGrowth * grindTime;
            float wobble = (Mathf.PerlinNoise(wobbleSeed, grindTime * 1.5f) - 0.5f) * 0.8f;
            balance += (balance * instability + wobble + command.Steer * Tuning.BalanceControl) * dt;
            if (Mathf.Abs(balance) >= 1f) Bail();
        }

        void LeaveRail(Vector3 extra, bool wasPopped)
        {
            rail = null;
            velocity += extra;
            groundNormal = Vector3.up;
            BeginAir(wasPopped);
            // A rail exit is not solid ground, so no late second pop from thin air.
            popped = true;
            railCooldown = Tuning.RailCooldown;
        }
    }
}
