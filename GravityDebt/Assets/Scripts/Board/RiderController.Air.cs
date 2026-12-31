using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    public sealed partial class RiderController
    {
        const float GroundCooldown = 0.12f;
        const float PredictStep = 0.08f;
        const int PredictSteps = 20;
        const float LateAfter = 0.25f;      // flips started this long after take-off are late flips
        const float RefineWindow = 0.14f;

        float airTime, groundCooldown, spinRate, stillTime, timeToLand;
        bool popped, vertAir, announced;
        Flick takeoff;
        readonly FlipClock flip = new FlipClock();
        FlipType queued;
        float sinceFlick = float.MaxValue;  // since the last flick we acted on, for corrections
        bool flickQueued;                   // and whether it went into the queue
        GrabType heldGrab;
        float takeoffFall;                  // how fast the slope we popped from was already dropping, 0 or below
        JumpReport thisJump;
        float jumpedFrom;
        bool awaitingPicture;
        Vector3 legPush;                    // m/s^2 left from the legs while they are still pushing off
        float pushingOff;                   // s left of it
        int straightenTo;                   // coming off a slide: 1 turns back nose first, -1 tail first, 0 nothing to do

        void ResetAir()
        {
            airTime = groundCooldown = spinRate = stillTime = 0f;
            timeToLand = PredictStep * PredictSteps;
            popped = vertAir = announced = false;
            takeoff = default;
            flip.Clear();
            queued = FlipType.None;
            sinceFlick = float.MaxValue;
            heldGrab = GrabType.None;
            takeoffFall = pushingOff = 0f;
            legPush = Vector3.zero;
            straightenTo = 0;
        }

        void Pop(Flick flick)
        {
            Vector3 n = groundNormal;
            Vector3 direction = n.y < Tuning.VertNormalY ? Vector3.up : Vector3.Slerp(n, Vector3.up, 0.5f);
            Vector3 rolling = Vector3.ProjectOnPlane(velocity, n);
            velocity = rolling;
            // The kick comes first when there is no push: BeginAir looks at how fast we rise beside a wall.
            float kick = PopMath.Speed(ride[StatId.PopSpeed], PopMath.Strength(flick, Tuning), Tuning);
            if (Tuning.PopTime <= 0f) velocity += direction * kick;
            BeginAir(true, flick);
            if (Tuning.PopTime > 0f) PushOff(direction, kick);
            thisJump = new JumpReport { Strength = PopMath.Strength(flick, Tuning) };
            jumpedFrom = body.position.y;
            awaitingPicture = true;
            GameEvents.RaisePopped();
            takeoffFall = Mathf.Min(0f, rolling.y);
        }

        /// <summary>The legs drive the board up over a few steps, and hold the weight meanwhile.</summary>
        void PushOff(Vector3 direction, float speed)
        {
            if (Tuning.PopTime <= 0f) { velocity += direction * speed; return; }
            pushingOff = Tuning.PopTime;
            legPush = direction * (speed / Tuning.PopTime) - Gravity;
        }

        void LeaveGround() => BeginAir(false, default);

        void BeginAir(bool wasPopped, Flick flick)
        {
            state = RiderState.Airborne;
            ResetAir();
            popped = wasPopped;
            takeoff = flick;
            announced = !wasPopped;     // the name waits a moment, in case the flick is still being corrected
            groundCooldown = GroundCooldown;
            pushing = sliding = false;
            manual = 0;
            hoverGap = settleTime = 0f;
            bufferedAge = float.MaxValue;
            hasCandidate = false;
            doublePopUsed = dashUsed = false;
            combo.BeginAir(wasPopped, flick.Nollie);
            if (wasPopped)
            {
                sinceFlick = 0f;
                flickQueued = false;
                if (flick.Flip != FlipType.None) flip.Start(flick.Flip, false, FlipClock.StartDelay, Tuning.FlipTime);
                visual.Pop(flick.Nollie);
            }

            // Off a near-vertical wall: go straight up beside it, drifting out just enough to come back down onto it.
            Vector3 outward = Vector3.ProjectOnPlane(groundNormal, Vector3.up);
            vertAir = groundNormal.y < Tuning.VertNormalY && velocity.y > 1f && outward.sqrMagnitude > 1e-4f;
            if (vertAir)
            {
                outward.Normalize();
                velocity += outward * (Tuning.VertDrift - Vector3.Dot(velocity, outward));
            }
        }

        /// <summary>Downward pull at a vertical speed. Pops hang on the way up and snap back down.</summary>
        Vector3 AirGravity(float rising)
        {
            // Against the slope we left: downhill the board already drops, and the ollie is still on its way up.
            if (rising >= takeoffFall) return Gravity;
            if (SlowFalling) return Gravity * Tuning.SlowFallGravity;
            return popped ? Gravity * Tuning.FallGravity : Gravity;
        }

        bool SlowFalling => heldGrab != GrabType.None && stats.Has(Ability.SlowFall);

        void StepAir(float dt)
        {
            airTime += dt;
            thisJump.Height = Mathf.Max(thisJump.Height, body.position.y - jumpedFrom);
            groundCooldown -= dt;
            if (bufferedAge < float.MaxValue) bufferedAge += dt;
            if (sinceFlick < float.MaxValue) sinceFlick += dt;

            if (command.WantsPop && !popped && !wallRiding && airTime <= Tuning.CoyoteTime)
            {
                Pop(command.Flick);
                return;
            }
            bool landingSoon = PredictLanding(out Vector3 landingNormal);
            if (command.HasRefinement) CorrectFlick(command.Refinement);
            if (command.HasFlick) FlickInAir(command.Flick);
            if (command.BoostPressed) TryDash();
            if (!announced && airTime >= FlipClock.StartDelay)
            {
                announced = true;
                RaiseTrickStarted(TrickNamer.PopName(flip.Type, takeoff.Nollie));
            }
            if (wallRiding && StepWallRide(dt)) return;

            bool gliding = stats.Tier >= BoardTier.Glider && command.Glide && airTime > 0.1f;
            state = gliding ? RiderState.Gliding : RiderState.Airborne;
            velocity += (gliding ? Gravity : AirGravity(velocity.y)) * dt;
            if (pushingOff > 0f)
            {
                velocity += legPush * Mathf.Min(dt, pushingOff);
                pushingOff -= dt;
                if (pushingOff < 1e-4f) pushingOff = 0f;
            }
            if (SlowFalling && !gliding) velocity.y = Mathf.Max(velocity.y, Mathf.Min(-Tuning.SlowFallSpeed, velocity.y + 30f * dt));
            if (gliding)
            {
                velocity += GlideModel.Acceleration(velocity, command.Steer, command.Lean, ride[StatId.GlideLift],
                    Gravity.magnitude, Tuning.Glide) * dt;
            }
            else if (!vertAir)
            {
                Vector3 course = Vector3.ProjectOnPlane(velocity, Vector3.up);
                if (course.sqrMagnitude < 1f) course = Vector3.ProjectOnPlane(Nose * facing, Vector3.up);
                Vector3 side = Vector3.Cross(Vector3.up, course).normalized;
                velocity += side * (command.Steer * ride[StatId.AirControl] * dt);
                PullTowardRail(dt);
            }
            ApplyBoost((Nose * facing + Vector3.up * Tuning.BoostAirLift).normalized, dt);

            AlignInAir(gliding, landingSoon, landingNormal, dt);
            float turned = SpinInAir(gliding, dt);

            if (flip.Step(dt, timeToLand, help.FlipRush)) FinishFlip();
            else if (!flip.Active && queued != FlipType.None)
            {
                if (HasTimeFor(queued)) StartLateFlip(queued);
                queued = FlipType.None;
            }
            UpdateGrab(dt);
            combo.AddAir(dt, turned, gliding);

            if (TryStartGrind()) return;
            if (TryLand(dt)) return;

            // Wedged on an edge where neither wheels nor body find ground: quietly put the rider back.
            stillTime = body.linearVelocity.sqrMagnitude < 0.12f && touching ? stillTime + dt : 0f;
            if (stillTime > Tuning.UnstickTime) Place(safePosition, safeRotation);
        }

        // ---- Flicks --------------------------------------------------------------------------------------------------

        void FlickInAir(Flick wanted)
        {
            sinceFlick = 0f;
            flickQueued = false;
            if (wallRiding)
            {
                if (wanted.IsPop) JumpOffWall(wanted);
                return;
            }
            if (wanted.IsPop && velocity.y < 1f && timeToLand <= Tuning.PopBuffer)
            {
                buffered = wanted;
                bufferedAge = 0f;
                return;
            }
            if (wanted.IsPop || wanted.Flip == FlipType.None) TryDoublePop();
            if (wanted.Flip == FlipType.None)
            {
                if (wanted.IsPop) { buffered = wanted; bufferedAge = 0f; }
                return;
            }
            if (!flip.Active)
            {
                if (HasTimeFor(wanted.Flip)) StartLateFlip(wanted.Flip);
            }
            else if (!flip.TryDouble(wanted.Flip, timeToLand))
            {
                queued = wanted.Flip;
                flickQueued = true;
            }
            else RaiseTrickStarted(TrickNamer.PopName(flip.Type, takeoff.Nollie));
        }

        /// <summary>The stick was still turning when the last flick fired: change which flip that was.</summary>
        void CorrectFlick(FlipType better)
        {
            if (sinceFlick > RefineWindow) return;
            if (bufferedAge < Tuning.PopBuffer && timeToLand <= Tuning.PopBuffer) buffered = new Flick(buffered.Strength, better, buffered.Nollie, false, buffered.Accuracy);
            else if (flickQueued) queued = better;
            else if (better == FlipType.None) flip.Clear();
            else if (flip.Active) flip.Replace(better);
            else if (popped && airTime <= RefineWindow) flip.Start(better, false, 0f, Tuning.FlipTime);
            else if (HasTimeFor(better)) StartLateFlip(better);
        }

        /// <summary>Only the easiest setting protects players from flips they cannot catch.</summary>
        bool HasTimeFor(FlipType type) => !help.RefusesLateFlips || FlipClock.Fits(type, timeToLand);

        void StartLateFlip(FlipType type)
        {
            // Off a drop or a ramp the first flip is just that flip; after a pop it is a late one.
            flip.Start(type, popped && airTime > LateAfter, 0f, Tuning.FlipTime);
            RaiseTrickStarted(flip.Late ? "Late " + TrickNamer.FlipName(type) : TrickNamer.FlipName(type));
        }

        void FinishFlip()
        {
            combo.AddFlip(flip.Type, flip.Late);
            visual.Catch(flip.Type);
            flip.Clear();
        }

        // ---- Turning -------------------------------------------------------------------------------------------------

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
            else
            {
                float pitch = command.Pitch * facing * Tuning.AirPitchMax * Mathf.Clamp01((timeToLand - 0.1f) / 0.3f);
                goal = Quaternion.AngleAxis(pitch, rotation * Vector3.right) * goal;
            }

            Vector3 next = Vector3.RotateTowards(up, goal, help.AlignRate * Mathf.Deg2Rad * dt, 0f);
            rotation = Quaternion.FromToRotation(up, next) * rotation;
        }

        /// <returns>Degrees turned this step.</returns>
        float SpinInAir(bool gliding, float dt)
        {
            Vector3 up = Up;
            if (straightenTo != 0 && !gliding)
            {
                // Off a slide the board swings back the way it came, whatever the balance stick is doing.
                Vector3 way = Vector3.ProjectOnPlane(velocity, up) * straightenTo;
                float left = way.sqrMagnitude > 1f ? Vector3.SignedAngle(Nose, way, up) : 0f;
                float quick = Mathf.Clamp(Mathf.Abs(left) / Mathf.Max(timeToLand - 0.06f, 0.06f), 360f, 900f) * dt;
                float swing = Mathf.Clamp(left, -quick, quick);
                if (Mathf.Abs(left) <= quick) straightenTo = 0;
                spinRate = 0f;
                rotation = Quaternion.AngleAxis(swing, up) * rotation;
                return 0f;
            }
            float steer = Mathf.Abs(command.Steer);
            float wanted = gliding ? 0f : Mathf.Sign(command.Steer) * Mathf.InverseLerp(Tuning.SpinDeadZone, 0.9f, steer);
            bool finishing = timeToLand < help.FinishSpinWithin;
            if (finishing) wanted = 0f;
            spinRate = Mathf.MoveTowards(spinRate, wanted * ride[StatId.SpinSpeed], Tuning.SpinAcceleration * dt);
            float yaw = spinRate * dt;
            Vector3 course = Vector3.ProjectOnPlane(velocity, up);
            if (wanted == 0f && course.sqrMagnitude > 4f)
            {
                // Ease toward straight, nose or tail first, whichever is nearer.
                float off = NearestHalfTurn(Vector3.SignedAngle(Nose, course, up));
                float rate = finishing || Mathf.Abs(off) <= help.HeadingReach ? help.HeadingRate : 0f;
                if (finishing) rate = Mathf.Max(rate, Mathf.Min(Mathf.Abs(off) / Mathf.Max(timeToLand - dt, dt), 900f));
                if (finishing) yaw = 0f;
                yaw += Mathf.Clamp(off - yaw, -rate * dt, rate * dt);
            }
            rotation = Quaternion.AngleAxis(yaw, up) * rotation;
            return yaw;
        }

        void UpdateGrab(float dt)
        {
            GrabType wanted = GrabType.None;
            if (airTime > 0.05f && (command.GrabLeft || command.GrabRight))
            {
                // The front hand is the left one, or the right one for goofy riders.
                bool frontHand = GameSettings.Goofy ? command.GrabRight : command.GrabLeft;
                bool side = Mathf.Abs(command.Steer) > 0.6f;
                if (command.Lean > 0.5f) wanted = GrabType.Nose;
                else if (command.Lean < -0.5f) wanted = GrabType.Tail;
                else if (frontHand) wanted = side ? GrabType.Mute : GrabType.Melon;
                else wanted = side ? GrabType.Stalefish : GrabType.Indy;
                // Keep one grab until the hand lets go, whatever the stick does meanwhile.
                if (heldGrab != GrabType.None) wanted = heldGrab;
            }
            bool started = wanted != GrabType.None && heldGrab == GrabType.None;
            heldGrab = wanted;
            combo.HoldGrab(heldGrab, dt);
            if (started) RaiseTrickStarted(TrickNamer.GrabName(wanted));
        }

        // ---- Landing -------------------------------------------------------------------------------------------------

        /// <summary>Follows the falling path to find the surface we are about to meet, and sets timeToLand.</summary>
        bool PredictLanding(out Vector3 normal)
        {
            normal = Vector3.up;
            Vector3 p = body.position + Vector3.up * (0.08f - RideHeight);
            Vector3 v = velocity;
            if (pushingOff > 0f)
            {
                // The rest of the push happens before the first look ahead.
                Vector3 more = (legPush + Gravity) * pushingOff;
                p += (v + more * 0.5f) * pushingOff;
                v += more;
            }
            for (int i = 0; i < PredictSteps; i++)
            {
                Vector3 pull = AirGravity(v.y);
                Vector3 move = v * PredictStep + pull * (0.5f * PredictStep * PredictStep);
                float length = move.magnitude;
                if (length > 1e-3f && Physics.Raycast(p, move / length, out RaycastHit hit, length,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    timeToLand = pushingOff + (i + hit.distance / length) * PredictStep;
                    normal = hit.normal;
                    return true;
                }
                p += move;
                v += pull * PredictStep;
            }
            timeToLand = PredictSteps * PredictStep;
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
                FlipRemaining = flip.Remaining,
                ImpactSpeed = -Vector3.Dot(velocity, normal),
                HoldingGrab = heldGrab != GrabType.None
            };
            LandingVerdict verdict = LandingJudge.Judge(landing, ride[StatId.BailTolerance], help.Landing);
            if (verdict.Grade == LandingGrade.Bail || help.GrabBails && landing.HoldingGrab)
            {
                Bail();
                return;
            }

            if (popped)
            {
                thisJump.AirTime = airTime;
                thisJump.LandingSpeed = landing.ImpactSpeed;
                LastJump = thisJump;
            }
            if (flip.Active) FinishFlip();      // close enough to catch
            velocity = flow * (verdict.Grade == LandingGrade.Sketchy ? Tuning.SketchySpeedKeep : 1f);
            facing = Vector3.Dot(nose, flow) >= 0f ? 1 : -1;
            groundNormal = leadNormal = normal;
            curvature = 0f;
            heldGrab = GrabType.None;
            queued = FlipType.None;
            vertAir = false;
            spinRate = 0f;
            settleTime = Mathf.Lerp(Tuning.SloppySettleTime, Tuning.SettleTime, verdict.Cleanliness);
            steering = 0f;
            state = RiderState.Grounded;
            lineCleanliness = Mathf.Min(lineCleanliness, verdict.Cleanliness);
            visual.Land(landing.ImpactSpeed);
            if (command.Manual != 0 && !manualBlocked && flow.magnitude > Tuning.ManualMinSpeed) StartManual();    // the line goes on
            else EndLine();
            if (verdict.Grade == LandingGrade.Clean) Slam(landing.ImpactSpeed);
        }
    }
}
