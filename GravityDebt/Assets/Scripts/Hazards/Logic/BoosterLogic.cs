using UnityEngine;

namespace GravityDebt.Hazards
{
    /// <summary>Numbers and tests for boosters, in the spot's space.</summary>
    public static class BoosterLogic
    {
        public const float ReuseDelay = 1.2f, ChainWindow = 4f, TopLaunch = 34f;
        const float Gravity = 9.81f;

        /// <summary>Down the track, leaning back to the middle for riders who enter off centre.</summary>
        public static Vector3 Aim(float x, float length)
        {
            return new Vector3(-x, 0f, Mathf.Max(12f, length)).normalized;
        }

        /// <summary>At least floor, some gain on top of the speed now, never past TopLaunch and never slower than now.</summary>
        public static float Speed(float now, float gain, float floor) =>
            Mathf.Max(now, Mathf.Min(TopLaunch, Mathf.Max(floor, now + gain)));

        /// <summary>Upward speed, cut back so that the flight at this ground speed comes down within room metres.</summary>
        public static float Lift(float speed, float room, float wanted) =>
            Mathf.Min(wanted, Gravity * Mathf.Max(0f, room) / (2f * Mathf.Max(1f, speed)));

        /// <summary>Gates hit in a row: 1, 2, 3.</summary>
        public static float ChainFloor(int streak) => 13f + 4f * Mathf.Clamp(streak, 1, 3);

        /// <summary>Whether the path from a to b goes forward through an opening of this half width and height at z.</summary>
        public static bool Crossed(Vector3 a, Vector3 b, float z, out float x, out float y)
        {
            x = y = 0f;
            if (a.z >= z || b.z < z) return false;
            float t = (z - a.z) / (b.z - a.z);
            x = a.x + (b.x - a.x) * t;
            y = a.y + (b.y - a.y) * t;
            return true;
        }

        public static bool Fits(float x, float y, float centreX, float halfWidth, float height) =>
            Mathf.Abs(x - centreX) <= halfWidth && y > -1f && y <= height;

        /// <summary>Whether the path from a to b touches an upright column.</summary>
        public static bool InColumn(Vector3 a, Vector3 b, Vector3 centre, float radius, float height)
        {
            float dx = b.x - a.x, dz = b.z - a.z, ax = centre.x - a.x, az = centre.z - a.z;
            float along = dx * dx + dz * dz;
            float t = along > 1e-6f ? Mathf.Clamp01((ax * dx + az * dz) / along) : 1f;
            float ox = ax - dx * t, oz = az - dz * t, y = a.y + (b.y - a.y) * t;
            return ox * ox + oz * oz <= radius * radius && y > -1f && y <= height;
        }
    }

    /// <summary>Counts gates taken one after another.</summary>
    public sealed class GateChain
    {
        int streak, next;
        float age;

        /// <summary>Returns how many have now been hit in a row.</summary>
        public int Hit(int gate)
        {
            streak = gate == next && streak > 0 && age <= BoosterLogic.ChainWindow ? streak + 1 : 1;
            next = gate + 1;
            age = 0f;
            return streak;
        }

        public void Miss() => streak = 0;
        public void Step(float dt) => age += dt;
    }
}
