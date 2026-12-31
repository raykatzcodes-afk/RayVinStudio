using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>Low camera behind the direction of travel. It widens with speed and slides in front of walls.
    /// Distance, lens and shake come from GameSettings; a close or wide setting also drops the camera toward the ground.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class ChaseCamera : MonoBehaviour
    {
        public float SpeedWidening = 20f;   // extra field of view at FastSpeed
        public float FastSpeed = 22f;
        public float TurnTime = 0.22f;
        public float FollowTime = 0.07f;
        public float LookAhead = 0.16f;     // seconds of travel
        public float Radius = 0.25f;
        public float SnapDistance = 12f;    // a jump longer than this is a teleport

        float view = 62f;
        IRider rider;
        Camera lens;
        Vector3 focus, focusVelocity, heading = Vector3.forward, headingVelocity, look;
        float arm, distance = 4.6f, height = 1.5f, baseView = 62f, fastView = 82f;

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
            distance = Mathf.Clamp(GameSettings.CameraDistance, 2f, 10f);
            baseView = Mathf.Clamp(GameSettings.FieldOfView, 40f, 100f);
            fastView = Mathf.Min(baseView + SpeedWidening * Mathf.InverseLerp(115f, 60f, baseView), 108f);
            // Close and wide is the skate-video look: down by the wheels, looking slightly up at the rider.
            float close = Mathf.InverseLerp(4.6f, 3f, distance), wide = Mathf.InverseLerp(66f, 92f, baseView);
            height = Mathf.Lerp(Mathf.Lerp(1.5f, 2f, Mathf.InverseLerp(4.6f, 8f, distance)), 0.62f, Mathf.Clamp01(0.6f * close + 0.6f * wide));
            shake = GameSettings.CameraShake;
        }

        void OnBooster(Vector3 at) => kickVelocity.y += 110f;
        void OnSlam(Vector3 at, float radius) => kickVelocity.x += 3f;

        void UpdateKick(float dt)
        {
            RiderState state = rider.State;
            bool boosting = rider is RiderController r && r.IsBoosting;
            if (state == RiderState.Grounded && (lastState == RiderState.Airborne || lastState == RiderState.Gliding))
                kickVelocity.x += Mathf.Clamp(fallSpeed * 0.22f, 0f, 3f);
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
            arm = ArmVector().magnitude;
            kick = kickVelocity = Vector2.zero;
            view = baseView;
            lens.fieldOfView = view;
            Aim();
        }

        // A destroyed Unity object still looks non-null through an interface.
        bool HasRider() => rider is Object o && o != null;

        Vector3 Target() => rider.Transform.position + Vector3.up;

        void LateUpdate()
        {
            if (!HasRider()) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 target = Target();
            if ((target - focus).sqrMagnitude > SnapDistance * SnapDistance) { Snap(); return; }

            Vector3 velocity = rider.Velocity;
            focus = Vector3.SmoothDamp(focus, target, ref focusVelocity, FollowTime, Mathf.Infinity, dt);

            // Going straight up a wall there is no sideways travel, so keep the last heading.
            Vector3 flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
            if (flat.magnitude > 1.5f && rider.State != RiderState.Bailed)
            {
                Vector3 goal = flat.normalized;
                // Exactly opposite would smooth through zero; turn a little to one side first.
                if (Vector3.Dot(goal, heading) < -0.95f) goal = Vector3.Cross(Vector3.up, heading);
                heading = Vector3.SmoothDamp(heading, goal, ref headingVelocity, TurnTime, Mathf.Infinity, dt);
                heading.y = 0f;
                heading = heading.sqrMagnitude > 1e-4f ? heading.normalized : goal;
            }

            float blend = 1f - Mathf.Exp(-5f * dt);
            look = Vector3.Lerp(look, Vector3.ClampMagnitude(velocity * LookAhead, 3f), blend);
            float speed = Mathf.Clamp01(velocity.magnitude / FastSpeed);
            view = Mathf.Lerp(view, Mathf.Lerp(baseView, fastView, speed * speed), blend);
            UpdateKick(dt);
            lens.fieldOfView = Mathf.Clamp(view + kick.y, 30f, 115f);

            // Pull in at once when something blocks the view, ease back out afterwards.
            float free = FreeArm();
            arm = free < arm ? free : Mathf.Lerp(arm, free, 1f - Mathf.Exp(-4f * dt));
            Aim();
        }

        Vector3 ArmVector() => -heading * distance + Vector3.up * (height - 1f);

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
            Vector3 toward = focus + look + heading * 1.2f - position;
            if (toward.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(toward, Vector3.up);
        }
    }
}
