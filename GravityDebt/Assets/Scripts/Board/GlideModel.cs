using System;
using UnityEngine;

namespace GravityDebt.Board
{
    [Serializable]
    public sealed class GlideSettings
    {
        public float FullLiftSpeed = 11f;   // m/s at which lift reaches its full share of gravity
        public float SideAcceleration = 9f; // m/s^2 at full bank
        public float Drag = 0.006f;         // 1/m
        public float PitchEffect = 0.45f;   // how much pulling back or diving changes lift
        public float BankDrag = 0.3f;
        public float BankAngle = 35f;       // looks only
    }

    /// <summary>Lift and steering act at right angles to travel, so gliding trades height for speed and never creates energy.</summary>
    public static class GlideModel
    {
        /// <param name="steer">-1 left .. 1 right.</param>
        /// <param name="pitch">-1 pull up .. 1 dive.</param>
        /// <param name="liftFraction">Share of gravity cancelled at full speed.</param>
        /// <returns>Acceleration to add on top of gravity.</returns>
        public static Vector3 Acceleration(Vector3 velocity, float steer, float pitch, float liftFraction,
            float gravity, GlideSettings settings)
        {
            float speed = velocity.magnitude;
            if (speed < 0.5f) return Vector3.zero;
            Vector3 dir = velocity / speed;
            float power = Mathf.Clamp01(speed * speed / (settings.FullLiftSpeed * settings.FullLiftSpeed));

            Vector3 lift = Vector3.ProjectOnPlane(Vector3.up, dir);
            lift = lift.sqrMagnitude < 1e-4f ? Vector3.zero : lift.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            side = side.sqrMagnitude < 1e-4f ? Vector3.zero : side.normalized;

            float liftAmount = gravity * liftFraction * power * (1f - Mathf.Clamp(pitch, -1f, 1f) * settings.PitchEffect);
            float bank = Mathf.Clamp(steer, -1f, 1f);
            float drag = settings.Drag * speed * speed * (1f + settings.BankDrag * Mathf.Abs(bank));
            return lift * liftAmount + side * (bank * settings.SideAcceleration * power) - dir * drag;
        }
    }
}
