using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>Low camera behind the direction of travel. It widens with speed and slides in front of walls.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class ChaseCamera : MonoBehaviour
    {
        public float Distance = 4.6f;
        public float Height = 1.5f;
        public float BaseFieldOfView = 62f;
        public float FastFieldOfView = 84f;
        public float FastSpeed = 22f;
        public float TurnTime = 0.22f;
        public float FollowTime = 0.07f;
        public float LookAhead = 0.16f;     // seconds of travel
        public float Radius = 0.25f;
        public float SnapDistance = 12f;    // a jump longer than this is a teleport

        IRider rider;
        Camera lens;
        Vector3 focus, focusVelocity, heading = Vector3.forward, headingVelocity, look;
        float arm;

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
            arm = Distance;
            lens.fieldOfView = BaseFieldOfView;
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
            lens.fieldOfView = Mathf.Lerp(lens.fieldOfView, Mathf.Lerp(BaseFieldOfView, FastFieldOfView, speed * speed), blend);

            // Pull in at once when something blocks the view, ease back out afterwards.
            float free = FreeArm();
            arm = free < arm ? free : Mathf.Lerp(arm, free, 1f - Mathf.Exp(-4f * dt));
            Aim();
        }

        Vector3 ArmVector() => -heading * Distance + Vector3.up * (Height - 1f);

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
            Vector3 position = focus + ArmVector().normalized * arm;
            transform.position = position;
            Vector3 view = focus + look + heading * 1.2f - position;
            if (view.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(view, Vector3.up);
        }
    }
}
