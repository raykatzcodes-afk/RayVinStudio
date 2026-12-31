using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Hazards
{
    public enum PassResult { None, Hit, NearMiss }

    /// <summary>One enemy's view of the rider going by: at most one hit or one near miss per pass.</summary>
    public sealed class PassTracker
    {
        public const float Near = 1.2f, MinSpeed = 6f;
        const float ResetDistance = 2.5f, ResetTime = 0.5f, Cooldown = 1.5f;

        /// <summary>After a near miss: 0 a graze, 1 only just near.</summary>
        public float Closeness { get; private set; }

        bool touched, inside;
        float closest = float.MaxValue, speedThen, clearFor, wait;

        /// <summary>Distance is the gap to the nearest live danger, or float.MaxValue with none.</summary>
        public PassResult Step(float distance, float speed, float dt)
        {
            wait -= dt;
            if (distance <= 0f)
            {
                clearFor = 0f;
                if (touched) return PassResult.None;
                touched = true;
                return PassResult.Hit;
            }
            if (touched)
            {
                clearFor = distance > ResetDistance ? clearFor + dt : 0f;
                if (clearFor >= ResetTime) Reset();
                return PassResult.None;
            }
            if (distance < Near)
            {
                inside = true;
                if (distance < closest) { closest = distance; speedThen = speed; }
                return PassResult.None;
            }
            if (!inside) return PassResult.None;

            bool counts = speedThen >= MinSpeed && wait <= 0f;
            Closeness = Mathf.Clamp01(closest / Near);
            Reset();
            if (!counts) return PassResult.None;
            wait = Cooldown;
            return PassResult.NearMiss;
        }

        public void Reset()
        {
            touched = inside = false;
            closest = float.MaxValue;
            speedThen = clearFor = 0f;
        }
    }

    /// <summary>Notices every (re)spawn from the rider's movement and keeps the peace for a while after it.</summary>
    public sealed class SpawnGuard
    {
        public const float Peace = 3f;
        const float JumpSlack = 2.5f;

        float left = Peace;
        bool known, wasBailed;
        Vector3 last;

        public bool Active => left > 0f;
        /// <summary>The rider was moved in the latest step, so its path since the one before means nothing.</summary>
        public bool Teleported { get; private set; }

        public void Restart() { left = Peace; known = false; }

        public void Step(Vector3 position, Vector3 velocity, RiderState state, float dt)
        {
            left -= dt;
            float reach = velocity.magnitude * dt * 2f + JumpSlack;
            bool bailed = state == RiderState.Bailed;
            Teleported = !known || (position - last).sqrMagnitude > reach * reach || (wasBailed && !bailed);
            if (Teleported) left = Peace;
            known = true;
            wasBailed = bailed;
            last = position;
        }
    }
}
