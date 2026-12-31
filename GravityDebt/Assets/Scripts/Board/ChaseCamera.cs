using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>
    /// A filmer on a second board: low, close and a little to one side, rolling into turns and trailing a moment behind. The
    /// lens widens with speed. Distance, lens and shake come from GameSettings, and it slides in front of walls.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class ChaseCamera : MonoBehaviour
    {
        public float SpeedWidening = 16f;   // extra field of view at RideLook.FastSpeed
        public float SideStep = 0.24f;      // metres off the line at the default distance
        public float TiltPerTurn = 0.07f;   // degrees of roll per degree a second of turning
        public float MaxTilt = 9f;
        public float LookAhead = 0.16f;     // seconds of travel
        public float Radius = 0.25f;
        public float SnapDistance = 12f;    // a jump longer than this is a teleport

        float view = 62f;
        const float HopRoom = 0.5f;         // metres a jump may rise in the picture before the view goes up with it

        static readonly RideLook plain = new RideLook();
        RideLook Look => rider is RiderController r ? r.Base.Look : plain;

        IRider rider;
        Camera lens;
        Vector3 focus, focusVelocity, heading = Vector3.forward, headingVelocity, look;
        float arm, distance = 3.4f, height = 1f, aside = 0.55f, tilt, turning, baseView = 62f, fastView = 82f;

        // Kicks: a damped spring that landings and boosts push. x is a dip in metres, y a widening in degrees.
        Vector2 kick, kickVelocity;
        RiderState lastState;
        float fallSpeed;
        bool wasBoosting, shake = true;

        void OnEnable()
        {
            GameSettings.Changed += ReadSettings;
            GameEvents.BoosterUsed += OnBooster;
            GameEvents.SlamLanded += OnSlam;
            ReadSettings();
        }

        void OnDisable()
        {
            GameSettings.Changed -= ReadSettings;
            GameEvents.BoosterUsed -= OnBooster;
            GameEvents.SlamLanded -= OnSlam;
        }

        void ReadSettings()
        {
            // The setting is the longest the arm gets; the filmer works at a little over half of it.
            float setting = Mathf.Clamp(GameSettings.CameraDistance, 2f, 10f);
            distance = setting * 0.57f;
            baseView = Mathf.Clamp(GameSettings.FieldOfView, 40f, 100f);
            fastView = Mathf.Min(baseView + SpeedWidening * Mathf.InverseLerp(115f, 60f, baseView), 108f);
            // Closer or wider goes lower, down to the wheels.
            float wide = Mathf.InverseLerp(66f, 92f, baseView);
            height = Mathf.Max(0.5f, 0.42f + 0.18f * distance - 0.3f * wide);
            aside = SideStep * distance / 2.6f;
            shake = GameSettings.CameraShake;
        }

        void OnBooster(Vector3 at) => kickVelocity.y += 110f;
        void OnSlam(Vector3 at, float radius) => kickVelocity.x += 3f;

        void UpdateKick(float dt)
        {
            RiderState state = rider.State;
            bool boosting = rider is RiderController r && r.IsBoosting;
            if (state == RiderState.Grounded && (lastState == RiderState.Airborne || lastState == RiderState.Gliding))
                kickVelocity.x += Mathf.Clamp(fallSpeed * Look.LandingKick, 0f, 3f);
            if (state == RiderState.Bailed && lastState != RiderState.Bailed) kickVelocity.x += 2.5f;
            if (boosting && !wasBoosting) kickVelocity.y += 70f;
            wasBoosting = boosting;
            lastState = state;
            fallSpeed = Mathf.Max(0f, -rider.Velocity.y);
            if (!shake) { kick = kickVelocity = Vector2.zero; return; }
            // Small fixed steps keep the spring steady when a frame is long.
            for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.01f)
            {
                float step = Mathf.Min(left, 0.01f);
                kickVelocity += (-190f * kick - 20f * kickVelocity) * step;
                kick += kickVelocity * step;
            }
        }

        /// <summary>Uses the main camera when there is one, otherwise makes it.</summary>
        public static ChaseCamera Create(RiderController rider)
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                var go = new GameObject("Chase Camera") { tag = "MainCamera" };
                camera = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            camera.nearClipPlane = 0.1f;
            if (!camera.TryGetComponent(out ChaseCamera chase)) chase = camera.gameObject.AddComponent<ChaseCamera>();
            chase.lens = camera;
            chase.rider = rider;
            chase.ReadSettings();
            chase.Snap();
            return chase;
        }

        /// <summary>Jump straight behind the rider.</summary>
        public void Snap()
        {
            if (!HasRider()) return;
            Vector3 flat = Vector3.ProjectOnPlane(rider.Transform.forward, Vector3.up);
            heading = flat.sqrMagnitude > 1e-4f ? flat.normalized : Vector3.forward;
            headingVelocity = focusVelocity = Vector3.zero;
            focus = Target();
            look = Vector3.zero;
            tilt = turning = 0f;
            arm = ArmVector().magnitude;
            kick = kickVelocity = Vector2.zero;
            view = baseView;
            lens.fieldOfView = view;
            Aim();
        }

        // A destroyed Unity object still looks non-null through an interface.
        bool HasRider() => rider is Object o && o != null;

        bool InAir => rider.State == RiderState.Airborne;

        Vector3 Target() => rider.Transform.position + Vector3.up * 0.95f;

        void LateUpdate()
        {
            if (!HasRider()) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 target = Target();
            if ((target - focus).sqrMagnitude > SnapDistance * SnapDistance) { Snap(); return; }

            Vector3 velocity = rider.Velocity;
            // Aiming ahead of the rider cancels the lag of the smoothing, except for the bit we want.
            RideLook feel = Look;
            Vector3 lead = velocity * Mathf.Max(0f, feel.FollowTime - feel.Trail);
            float level = focus.y, rising = focusVelocity.y;
            focus = Vector3.SmoothDamp(focus, target + lead, ref focusVelocity, feel.FollowTime, Mathf.Infinity, dt);
            if (InAir && feel.HopTime > 0f)
            {
                // Hold the view level so a jump is seen to leave the ground. Big air still takes it along.
                focus.y = Mathf.SmoothDamp(level, target.y, ref rising, feel.HopTime, Mathf.Infinity, dt);
                focus.y = Mathf.Clamp(focus.y, target.y - HopRoom, target.y + HopRoom);
                focusVelocity.y = rising;
            }
            Vector3 oldHeading = heading;

            // Going straight up a wall there is no sideways travel, so keep the last heading.
            Vector3 flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
            if (flat.magnitude > 1.5f && rider.State != RiderState.Bailed)
            {
                Vector3 goal = flat.normalized;
                // Exactly opposite would smooth through zero; turn a little to one side first.
                if (Vector3.Dot(goal, heading) < -0.95f) goal = Vector3.Cross(Vector3.up, heading);
                heading = Vector3.SmoothDamp(heading, goal, ref headingVelocity, InAir ? feel.AirTurnTime : feel.TurnTime, Mathf.Infinity, dt);
                heading.y = 0f;
                heading = heading.sqrMagnitude > 1e-4f ? heading.normalized : goal;
            }

            float yaw = Vector3.SignedAngle(oldHeading, heading, Vector3.up) / dt;
            turning = Mathf.Lerp(turning, Mathf.Clamp(yaw, -200f, 200f), 1f - Mathf.Exp(-8f * dt));
            tilt = Mathf.Lerp(tilt, InAir ? 0f : Mathf.Clamp(-turning * TiltPerTurn, -MaxTilt, MaxTilt), 1f - Mathf.Exp(-5f * dt));

            float blend = 1f - Mathf.Exp(-5f * dt);
            // Hops do not nod the view; long climbs and drops still tip it.
            Vector3 ahead = velocity;
            if (InAir) ahead.y = Mathf.Sign(ahead.y) * Mathf.Max(0f, Mathf.Abs(ahead.y) - 6f);
            look = Vector3.Lerp(look, Vector3.ClampMagnitude(ahead * LookAhead, 3f), blend);
            float speed = Mathf.Clamp01(velocity.magnitude / feel.FastSpeed);
            view = Mathf.Lerp(view, Mathf.Lerp(baseView, fastView, speed * speed), blend);
            UpdateKick(dt);
            lens.fieldOfView = Mathf.Clamp(view + kick.y, 30f, 115f);

            // Pull in at once when something blocks the view, ease back out afterwards.
            float free = FreeArm();
            arm = free < arm ? free : Mathf.Lerp(arm, free, 1f - Mathf.Exp(-4f * dt));
            Aim();
        }

        // A wider lens moves in, so the rider stays large at speed.
        float Closer => Mathf.Lerp(1f, Mathf.Tan(baseView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(Mathf.Max(baseView, view) * 0.5f * Mathf.Deg2Rad), 0.75f);

        Vector3 ArmVector() => -heading * (distance * Look.Closer * Closer) + Vector3.Cross(Vector3.up, heading) * aside + Vector3.up * (height - 0.95f)
            - Vector3.up * Mathf.Clamp(look.y * 0.35f, -0.9f, 0.35f);

        float FreeArm()
        {
            Vector3 full = ArmVector();
            float length = full.magnitude;
            return Physics.SphereCast(focus, Radius, full / length, out RaycastHit hit, length,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? Mathf.Max(0.8f, hit.distance)
                : length;
        }

        void Aim()
        {
            Vector3 position = focus + ArmVector().normalized * arm + Vector3.down * kick.x;
            transform.position = position;
            Vector3 toward = focus + look + heading * 5f + Vector3.up * 0.1f - position;
            if (toward.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(toward, Vector3.up) * Quaternion.Euler(0f, 0f, tilt);
        }
    }
}
