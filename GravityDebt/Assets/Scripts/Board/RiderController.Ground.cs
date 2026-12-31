using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    public sealed partial class RiderController
    {
        struct GroundHit
        {
            public Vector3 Normal;
            public float Height;            // board above surface, averaged; negative when sunk in
            public int Count;
            public Vector3 FrontNormal, RearNormal;
            public int FrontCount, RearCount;
            public bool OnWater, Moving;
        }

        Vector3 groundNormal = Vector3.up;
        Vector3 leadNormal = Vector3.up;    // under the wheels in front, on the last step they touched
        float curvature;        // 1/m, positive in a hollow such as a quarter pipe
        float pushPhase;
        bool pushing, pushLeftFoot, sliding;
        float hoverGap;
        Flick buffered;
        float bufferedAge = float.MaxValue;
        int manual;             // -1 on the tail, 1 on the nose
        bool manualBlocked;     // lost the last one: the stick has to be let go first
        float manualBalance, manualTime, manualSeed;
        float settleTime;
        float lineCleanliness = 1f;     // the worst landing in the current line

        void ResetGround()
        {
            groundNormal = leadNormal = Vector3.up;
            curvature = 0f;
            pushPhase = 0f;
            pushing = sliding = manualBlocked = false;
            manual = 0;
            hoverGap = settleTime = 0f;
            bufferedAge = float.MaxValue;
            lineCleanliness = 1f;
        }

        /// <summary>Four rays at the wheels, cast along the board's own down.</summary>
        bool Probe(float reach, out GroundHit ground)
        {
            ground = default;
            Vector3 up = Up;
            Vector3 normals = Vector3.zero, front = Vector3.zero, rear = Vector3.zero;
            float heights = 0f;
            int solid = Physics.DefaultRaycastLayers & ~(1 << WaterLayer);
            for (int i = 0; i < 4; i++)
            {
                bool isFront = i < 2;
                var offset = new Vector3((i & 1) == 0 ? -Tuning.WheelHalfWidth : Tuning.WheelHalfWidth, 0f,
                    isFront ? Tuning.WheelHalfBase : -Tuning.WheelHalfBase);
                Vector3 origin = body.position + rotation * offset + up * Tuning.ProbeLift;
                float length = Tuning.ProbeLift + reach;
                bool hit = Physics.Raycast(origin, -up, out RaycastHit info, length, solid, QueryTriggerInteraction.Ignore);
                if (Hovering && Physics.Raycast(origin, -up, out RaycastHit wet, hit ? info.distance : length,
                        1 << WaterLayer, QueryTriggerInteraction.Collide))
                {
                    info = wet;
                    hit = true;
                    ground.OnWater = true;
                }
                if (!hit || Vector3.Dot(info.normal, up) < 0.3f) continue;
                ground.Count++;
                normals += info.normal;
                heights += info.distance - Tuning.ProbeLift;
                if (info.rigidbody != null) ground.Moving = true;
                if (isFront) { front += info.normal; ground.FrontCount++; }
                else { rear += info.normal; ground.RearCount++; }
            }
            if (ground.Count == 0) return false;
            ground.Normal = normals.normalized;
            ground.Height = heights / ground.Count;
            ground.FrontNormal = front.normalized;
            ground.RearNormal = rear.normalized;
            return true;
        }

        void StepGround(float dt)
        {
            if (command.WantsPop)
            {
                Pop(command.Flick);
                return;
            }
            if (bufferedAge < Tuning.PopBuffer)
            {
                Pop(buffered);
                return;
            }
            bufferedAge = float.MaxValue;

            float reach = Hovering ? RideHeight * 1.8f + 0.4f : Tuning.StickDistance;
            if (!Probe(reach, out GroundHit ground))
            {
                if (Hovering && hoverGap < Tuning.HoverGapTime)
                {
                    hoverGap += dt;
                    velocity += Gravity * (Tuning.HoverGapGravity * dt);
                    ApplyBoost(Nose * facing, dt);
                    return;
                }
                LeaveGround();
                return;
            }
            hoverGap = 0f;

            Vector3 n = ground.Normal;
            // Speed along the surface survives a change of slope; that is what makes transitions rideable.
            Vector3 along = Vector3.ProjectOnPlane(velocity, groundNormal);
            float speed = along.magnitude;
            float lift = Vector3.Dot(velocity, groundNormal);
            Vector3 flow = Vector3.ProjectOnPlane(along, n);
            flow = flow.sqrMagnitude > 1e-6f ? flow.normalized * speed : Vector3.zero;

            if (LaunchesOffCrest(ground, flow, speed) || (n.y < -0.05f && speed < Tuning.InvertedMinSpeed))
            {
                if (Tuning.LipByFrontWheels && leadNormal.y < groundNormal.y) groundNormal = leadNormal;
                LeaveGround();
                return;
            }
            if ((facing > 0 ? ground.FrontCount : ground.RearCount) > 0) leadNormal = facing > 0 ? ground.FrontNormal : ground.RearNormal;

            float bend = speed > 1f ? -Vector3.Dot(flow / speed, n - groundNormal) / (speed * dt) : 0f;
            curvature = Mathf.Lerp(curvature, Mathf.Clamp(bend, -2f, 2f), 1f - Mathf.Exp(-8f * dt));
            groundNormal = n;

            flow += Vector3.ProjectOnPlane(Gravity, n) * dt;
            Vector3 up = Up;
            Vector3 newUp = Vector3.Slerp(up, n, 1f - Mathf.Exp(-Tuning.AlignRate * dt));
            rotation = Quaternion.FromToRotation(up, newUp) * rotation;

            Settle(flow, n, dt);
            Vector3 noseFlat = Vector3.ProjectOnPlane(Nose, n).normalized;
            float noseSpeed = Vector3.Dot(flow, noseFlat);
            if (noseSpeed * facing < -0.4f) facing = -facing;

            StepManual(speed, dt);
            if (state != RiderState.Grounded) return;
            sliding = manual == 0 && command.Brake && Mathf.Abs(command.Steer) > 0.5f && speed > Tuning.SlideMinSpeed;
            flow = sliding ? Slide(flow, n, dt) : Carve(flow, n, dt);
            flow = Drive(flow, n, dt);

            // Height control: wheels are pulled firmly to the surface, a hoverboard rides a damped spring.
            float error = ground.Height - RideHeight;
            if (Hovering)
                lift += (-error * Tuning.HoverSpring - lift * Tuning.HoverDamping) * dt;
            else
                lift = Mathf.Clamp(-error * 0.35f / dt, -3f, 6f);
            velocity = flow + n * lift;
            ApplyBoost(Vector3.ProjectOnPlane(Nose, n).normalized * facing, dt);

            TrackSafeSpot(dt, n.y > 0.95f && ground.Count == 4 && !ground.OnWater && !ground.Moving);
        }

        /// <summary>Swings a crooked landing straight over a few frames instead of letting it scrub all the speed.</summary>
        void Settle(Vector3 flow, Vector3 n, float dt)
        {
            if (settleTime <= 0f) return;
            settleTime -= dt;
            if (flow.sqrMagnitude < 4f) return;
            float off = NearestHalfTurn(Vector3.SignedAngle(Nose, flow, n));
            float most = help.SettleRate * dt;
            rotation = Quaternion.AngleAxis(Mathf.Clamp(off, -most, most), n) * rotation;
        }

        /// <summary>The smallest turn that lines the board up, nose or tail first. -90..90.</summary>
        static float NearestHalfTurn(float off) => off > 90f ? off - 180f : off < -90f ? off + 180f : off;

        // ---- Manuals -------------------------------------------------------------------------------------------------

        void StepManual(float speed, float dt)
        {
            if (command.Manual == 0) manualBlocked = false;
            if (manual == 0)
            {
                if (command.Manual != 0 && !manualBlocked && speed > Tuning.ManualMinSpeed) StartManual();
                return;
            }
            if (command.Manual != manual || speed < Tuning.ManualMinSpeed * 0.7f)
            {
                EndLine();
                return;
            }
            manualTime += dt;
            combo.HoldManual(dt);
            float instability = (Tuning.ManualInstability + Tuning.ManualInstabilityGrowth * manualTime) * help.Wobble;
            float wobble = (Mathf.PerlinNoise(manualSeed, manualTime * 1.2f) - 0.5f) * 0.7f * help.Wobble;
            manualBalance += (manualBalance * instability + wobble + command.Lean * Tuning.ManualControl) * dt;
            if (Mathf.Abs(manualBalance) < 1f) return;
            manualBlocked = true;
            if (help.FallsOffBalance) { Bail(); return; }
            lineCleanliness = Mathf.Min(lineCleanliness, 0.5f);
            EndLine();
        }

        void StartManual()
        {
            manual = command.Manual;
            manualBalance = manualTime = 0f;
            manualSeed = Random.value * 10f;
            combo.BeginManual(manual > 0);
            RaiseTrickStarted(manual > 0 ? "Nose Manual" : "Manual");
        }

        /// <summary>All wheels down: everything since the last flat roll is paid out as one trick.</summary>
        void EndLine()
        {
            manual = 0;
            combo.Finish();
            string name = combo.Name;
            int score = combo.Score;
            float clean = lineCleanliness;
            combo.Clear();
            lineCleanliness = 1f;
            if (score <= 0) return;
            if (stats.Has(Ability.TrickFuel)) fuel = Mathf.Min(1f, fuel + Mathf.Clamp(score / 800f, 0.1f, 0.6f));
            GameEvents.RaiseTrickLanded(new TrickResult(name, score, clean, RideNames.Show(name, stats.Class)));
        }

        bool LaunchesOffCrest(GroundHit ground, Vector3 flow, float speed)
        {
            if (Hovering || speed < Tuning.CrestLaunchSpeed || ground.FrontCount == 0 || ground.RearCount == 0) return false;
            Vector3 ahead = facing > 0 ? ground.FrontNormal : ground.RearNormal;
            Vector3 behind = facing > 0 ? ground.RearNormal : ground.FrontNormal;
            return Vector3.Dot(flow, ahead - behind) > 0f && Vector3.Angle(ahead, behind) > Tuning.CrestLaunchAngle;
        }

        Vector3 Carve(Vector3 flow, Vector3 n, float dt)
        {
            float speed = flow.magnitude;
            float grip = ride[StatId.Grip];
            if (settleTime > 0f) grip *= Tuning.LandingGrip;
            float fast = Mathf.Clamp01(speed / Mathf.Max(1f, ride[StatId.TopSpeed]));
            float rate = ride[StatId.TurnRate] * Mathf.Lerp(1f, Tuning.HighSpeedTurn, fast);
            // Nobody leans further than they can stand: the faster, the wider the turn.
            if (Tuning.TurnG > 0f) rate = Mathf.Min(rate, Tuning.TurnG * TurnShare / Mathf.Max(speed, 0.5f) * Mathf.Rad2Deg);
            float yaw = steering * GameSettings.SteerSensitivity * rate * (manual != 0 ? 0.6f : 1f) * dt;
            rotation = Quaternion.AngleAxis(yaw, n) * rotation;

            // Velocity turns with the board as far as the wheels can hold, so a carve costs almost nothing.
            float demand = speed * Mathf.Abs(yaw) * Mathf.Deg2Rad / dt;
            float hold = grip * Tuning.GripToLateralG;
            float follow = demand > hold ? hold / demand : 1f;
            flow = Quaternion.AngleAxis(yaw * follow, n) * flow;
            turnLean = Mathf.Atan(speed * yaw * follow * Mathf.Deg2Rad / dt / Gravity.magnitude) * Mathf.Rad2Deg;
            flow *= 1f - Tuning.CarveLoss * ride.CarveLoss * Mathf.Abs(yaw) * Mathf.Deg2Rad;

            Vector3 nose = Vector3.ProjectOnPlane(Nose, n).normalized;
            Vector3 forward = nose * Vector3.Dot(flow, nose);
            return forward + (flow - forward) * Mathf.Exp(-grip * dt);
        }

        /// <summary>Turn upgrades and riders tighten fast turns as much as slow ones.</summary>
        float TurnShare => ride[StatId.TurnRate] / basis.Stats[StatId.TurnRate];

        Vector3 Slide(Vector3 flow, Vector3 n, float dt)
        {
            Vector3 travel = Vector3.ProjectOnPlane(Nose * facing, n).normalized;
            float angle = Vector3.SignedAngle(flow, travel, n);
            float yaw = command.Steer * ride[StatId.TurnRate] * 1.6f * dt;
            if (Mathf.Abs(angle) > Tuning.SlideMaxAngle && Mathf.Sign(angle) == Mathf.Sign(yaw)) yaw = 0f;
            rotation = Quaternion.AngleAxis(yaw, n) * rotation;
            flow = Quaternion.AngleAxis(yaw * 0.3f, n) * flow;

            Vector3 nose = Vector3.ProjectOnPlane(Nose, n).normalized;
            Vector3 forward = nose * Vector3.Dot(flow, nose);
            flow = forward + (flow - forward) * Mathf.Exp(-Tuning.SlideGrip * dt);
            return Vector3.MoveTowards(flow, Vector3.zero, Tuning.SlideFriction * ride.SlideFriction * dt);
        }

        /// <summary>Pushing, pumping, braking and drag.</summary>
        Vector3 Drive(Vector3 flow, Vector3 n, float dt)
        {
            float speed = flow.magnitude;
            float top = Mathf.Max(1f, ride[StatId.TopSpeed]);
            Vector3 travel = Vector3.ProjectOnPlane(Nose * facing, n).normalized;

            // A tap still gives a whole kick: a stroke that has begun finishes its driving half.
            bool wants = command.Push || pushing && pushPhase < 0.5f;
            bool wasPushing = pushing;
            pushing = wants && !command.Brake && manual == 0 && n.y > Tuning.PushMinNormalY && crouch < 0.5f;
            if (pushing && command.Push && (!wasPushing || pushPhase >= 0.5f)) pushLeftFoot = command.PushLeft && !command.PushRight;
            if (pushing)
            {
                // Strokes, not an engine: half of each cycle drives, half swings the leg back.
                if (pushPhase < 0.5f)
                    flow += travel * (ride[StatId.PushAcceleration] * Mathf.Clamp01((top - speed) / (Tuning.PushFade * top))
                        * (1f + Tuning.PushSnap * (1f - 4f * pushPhase)) * dt);
                pushPhase = Mathf.Repeat(pushPhase + dt / Tuning.PushPeriod, 1f);
            }
            else pushPhase = 0f;

            // Standing up against the extra weight in a hollow does work. Holding push does a weaker version for you.
            if (curvature > 0.05f && speed > 1.5f && speed < top * Tuning.PumpSpeedLimit)
            {
                float extension = Mathf.Max(0f, -crouchSpeed);
                if (command.Push && !pushing) extension = Mathf.Max(extension, Tuning.AutoPump);
                flow += flow / speed * (speed * curvature * extension * Tuning.PumpTravel * dt);
            }

            if (command.Brake && !sliding && manual == 0)
                flow = Vector3.MoveTowards(flow, Vector3.zero, Tuning.BrakeDeceleration * ride.Brake * dt);
            float drag = Tuning.AirDrag * speed * speed + Tuning.RollingDrag * ride.Rolling;
            return Vector3.MoveTowards(flow, Vector3.zero, drag * dt);
        }
    }
}
