using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    public sealed partial class RiderController
    {
        const float GroundCooldown = 0.12f;
        const float PredictStep = 0.1f;
        const int PredictSteps = 16;

        float airTime, groundCooldown, spinRate, stillTime;
        bool popped, vertAir;
        FlipType flip;
        float flipProgress;     // 0..1
        GrabType heldGrab;

        void ResetAir()
        {
            airTime = groundCooldown = spinRate = stillTime = 0f;
            popped = vertAir = false;
            flip = FlipType.None;
            flipProgress = 0f;
            heldGrab = GrabType.None;
        }

        float FlipRemaining
        {
            get
            {
                if (flip == FlipType.None) return 0f;
                Vector2 turn = TrickNamer.FlipRotation(flip);
                return (1f - flipProgress) * Mathf.Max(Mathf.Abs(turn.x), Mathf.Abs(turn.y));
            }
        }

        void Pop(float strength, FlipType type)
        {
            float speed = stats[StatId.PopSpeed] * Mathf.Lerp(Tuning.MinPop, 1f, Mathf.Clamp01(strength));
            Vector3 n = groundNormal;
            Vector3 direction = n.y < Tuning.VertNormalY ? Vector3.up : Vector3.Slerp(n, Vector3.up, 0.5f);
            velocity = Vector3.ProjectOnPlane(velocity, n) + direction * speed;
            BeginAir(true);
            if (type != FlipType.None) StartFlip(type);
            else GameEvents.RaiseTrickStarted(TrickNamer.FlipName(FlipType.None));
        }

        void LeaveGround() => BeginAir(false);

        void BeginAir(bool wasPopped)
        {
            state = RiderState.Airborne;
            ResetAir();
            popped = wasPopped;
            groundCooldown = GroundCooldown;
            pushing = false;
            hoverGap = 0f;
            bufferedAge = float.MaxValue;
            hasCandidate = false;
            combo.BeginAir(wasPopped);

            // Off a near-vertical wall: go straight up beside it, drifting out just enough to come back down onto it.
            Vector3 outward = Vector3.ProjectOnPlane(groundNormal, Vector3.up);
            vertAir = groundNormal.y < Tuning.VertNormalY && velocity.y > 1f && outward.sqrMagnitude > 1e-4f;
            if (vertAir)
            {
                outward.Normalize();
                velocity += outward * (Tuning.VertDrift - Vector3.Dot(velocity, outward));
            }
        }

        void StartFlip(FlipType type)
        {
            flip = type;
            flipProgress = 0f;
            GameEvents.RaiseTrickStarted(TrickNamer.FlipName(type));
        }

        void StepAir(float dt)
        {
            airTime += dt;
            groundCooldown -= dt;
            bufferedAge = bufferedAge < float.MaxValue ? bufferedAge + dt : bufferedAge;

            if (command.HasFlick)
            {
                Flick wanted = command.Flick;
                if (wanted.Strength > 0f && !popped && airTime <= Tuning.CoyoteTime)
                {
                    Pop(wanted.Strength, wanted.Flip);
                    return;
                }
                if (wanted.Flip == FlipType.None)
                {
                    bufferedFlip = FlipType.None;
                    bufferedStrength = wanted.Strength;
                    bufferedAge = 0f;
                }
                else if (flip == FlipType.None) StartFlip(wanted.Flip);
            }

            bool gliding = stats.Tier >= BoardTier.Glider && command.Glide && airTime > 0.1f;
            state = gliding ? RiderState.Gliding : RiderState.Airborne;
            velocity += Gravity * dt;
            if (gliding)
            {
                velocity += GlideModel.Acceleration(velocity, command.Steer, command.Lean, stats[StatId.GlideLift],
                    Gravity.magnitude, Tuning.Glide) * dt;
            }
            else if (!vertAir)
            {
                Vector3 course = Vector3.ProjectOnPlane(velocity, Vector3.up);
                if (course.sqrMagnitude < 1f) course = Vector3.ProjectOnPlane(Nose * facing, Vector3.up);
                Vector3 side = Vector3.Cross(Vector3.up, course).normalized;
                velocity += side * (command.Steer * stats[StatId.AirControl] * dt);
            }
            ApplyBoost((Nose * facing + Vector3.up * Tuning.BoostAirLift).normalized, dt);

            bool landingSoon = PredictLanding(out Vector3 landingNormal);
            AlignInAir(gliding, landingSoon, landingNormal, dt);
            float turned = SpinInAir(gliding, dt);

            if (flip != FlipType.None)
            {
                flipProgress += dt / TrickNamer.FlipDuration(flip);
                if (flipProgress >= 1f) FinishFlip();
            }
            UpdateGrab(dt);
            combo.AddAir(dt, turned, gliding);

            if (TryStartGrind()) return;
            if (TryLand(dt)) return;

            // Wedged on an edge where neither wheels nor body find ground: quietly put the rider back.
            stillTime = body.linearVelocity.sqrMagnitude < 0.12f && touching ? stillTime + dt : 0f;
            if (stillTime > Tuning.UnstickTime) Place(safePosition, safeRotation);
        }

        void FinishFlip()
        {
            combo.AddFlip(flip);
            flip = FlipType.None;
            flipProgress = 0f;
        }

        void AlignInAir(bool gliding, bool landingSoon, Vector3 landingNormal, float dt)
        {
            Vector3 up = Up;
            Vector3 goal = Vector3.up;
            if (landingSoon && (vertAir || landingNormal.y > Tuning.VertNormalY)) goal = landingNormal;
            else if (vertAir) goal = groundNormal;

            if (gliding)
            {
                Vector3 course = Vector3.ProjectOnPlane(velocity, Vector3.up);
                if (course.sqrMagnitude > 1f)
                    goal = Quaternion.AngleAxis(-command.Steer * Tuning.Glide.BankAngle, course.normalized) * Vector3.up;
            }
            else goal = Quaternion.AngleAxis(command.Pitch * facing * Tuning.AirPitchMax, rotation * Vector3.right) * goal;

            Vector3 next = Vector3.RotateTowards(up, goal, Tuning.AirAlignRate * Mathf.Deg2Rad * dt, 0f);
            rotation = Quaternion.FromToRotation(up, next) * rotation;
        }

        /// <returns>Degrees turned this step.</returns>
        float SpinInAir(bool gliding, float dt)
        {
            Vector3 up = Up;
            spinRate = Mathf.MoveTowards(spinRate, command.Spin * stats[StatId.SpinSpeed], Tuning.SpinAcceleration * dt);
            float yaw = spinRate * dt;
            Vector3 course = Vector3.ProjectOnPlane(velocity, up);
            if (Mathf.Abs(command.Spin) < NoSpin && course.sqrMagnitude > 4f)
            {
                // Ease toward straight, nose or tail first, whichever is nearer.
                float off = Vector3.SignedAngle(Nose, course, up);
                if (off > 90f) off -= 180f;
                else if (off < -90f) off += 180f;
                float rate = Tuning.HeadingAssist * (gliding ? 2f : 1f) * dt;
                yaw += Mathf.Clamp(off - yaw, -rate, rate);
            }
            rotation = Quaternion.AngleAxis(yaw, up) * rotation;
            return yaw;
        }

        void UpdateGrab(float dt)
        {
            GrabType wanted = GrabType.None;
            if (airTime > 0.05f && (command.GrabLeft || command.GrabRight))
            {
                if (command.Lean > 0.5f) wanted = GrabType.Nose;
                else if (command.Lean < -0.5f) wanted = GrabType.Tail;
                else wanted = command.GrabRight ? GrabType.Indy : GrabType.Melon;
                // Keep one grab until the hand lets go, whatever the stick does meanwhile.
                if (heldGrab != GrabType.None) wanted = heldGrab;
            }
            bool started = wanted != GrabType.None && heldGrab == GrabType.None;
            heldGrab = wanted;
            combo.HoldGrab(heldGrab, dt);
            if (started) GameEvents.RaiseTrickStarted(TrickNamer.GrabName(wanted));
        }

        /// <summary>Follows the ballistic path for a moment to find the surface we are about to meet.</summary>
        bool PredictLanding(out Vector3 normal)
        {
            normal = Vector3.up;
            int mask = Physics.DefaultRaycastLayers;
            Vector3 p = body.position + Up * 0.3f;
            Vector3 v = velocity;
            for (int i = 0; i < PredictSteps; i++)
            {
                v += Gravity * PredictStep;
                Vector3 move = v * PredictStep;
                float length = move.magnitude;
                if (length > 1e-3f && Physics.Raycast(p, move / length, out RaycastHit hit, length, mask,
                        QueryTriggerInteraction.Ignore))
                {
                    normal = hit.normal;
                    return true;
                }
                p += move;
            }
            return false;
        }

        bool TryLand(float dt)
        {
            if (groundCooldown > 0f) return false;
            float fall = Mathf.Max(0f, -Vector3.Dot(velocity, Up));
            if (Probe(RideHeight + fall * dt + 0.03f, out GroundHit ground) && Vector3.Dot(velocity, ground.Normal) <= 0.3f)
            {
                Land(ground.Normal);
                return true;
            }
            if (touching && touchNormal.y > 0.5f && Vector3.Dot(velocity, touchNormal) <= 0.5f)
            {
                Land(touchNormal);
                return true;
            }
            return false;
        }

        void Land(Vector3 normal)
        {
            Vector3 flow = Vector3.ProjectOnPlane(velocity, normal);
            Vector3 nose = Vector3.ProjectOnPlane(Nose, normal);
            var landing = new LandingInput
            {
                SurfaceAngle = Vector3.Angle(Up, normal),
                HeadingAngle = flow.magnitude > 2f ? Vector3.Angle(nose, flow) : 0f,
                FlipRemaining = FlipRemaining,
                ImpactSpeed = -Vector3.Dot(velocity, normal),
                HoldingGrab = heldGrab != GrabType.None
            };
            LandingVerdict verdict = LandingJudge.Judge(landing, stats[StatId.BailTolerance], Tuning.Landing);
            if (verdict.Grade == LandingGrade.Bail)
            {
                Bail();
                return;
            }

            if (flip != FlipType.None) FinishFlip();    // close enough to catch
            velocity = flow * (verdict.Grade == LandingGrade.Sketchy ? Tuning.SketchySpeedKeep : 1f);
            facing = Vector3.Dot(nose, flow) >= 0f ? 1 : -1;
            groundNormal = normal;
            curvature = 0f;
            heldGrab = GrabType.None;
            vertAir = false;
            spinRate = 0f;
            state = RiderState.Grounded;
            combo.Finish();
            string name = combo.Name;
            int score = combo.Score;
            combo.Clear();
            if (score > 0) GameEvents.RaiseTrickLanded(new TrickResult(name, score, verdict.Cleanliness));
        }
    }
}
