using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.Hazards
{
    /// <summary>
    /// A solid or harmful shape in the spot's space (x across, y up, z along travel): a capsule from A to B, or a
    /// ring lying flat round A.
    /// </summary>
    public struct Danger
    {
        public Vector3 A, B;
        public float Radius;
        /// <summary>Above 0 makes it a ring of this size round A.</summary>
        public float RingRadius;
        /// <summary>Touching it now is a hit.</summary>
        public bool Live;
        /// <summary>Something with weight that a rider can bounce off with Ricochet.</summary>
        public bool Body;
        public bool Shown;
        /// <summary>Flies on its own; used up when it touches the rider.</summary>
        public bool Shot;
        public Vector3 Facing;
        /// <summary>Degrees round the model's own axis: rolling, spinning.</summary>
        public float Roll;

        public void Place(Vector3 at) { A = at; B = at; }
        public Vector3 Middle => (A + B) * 0.5f;
    }

    /// <summary>A warning painted on the ground. Level fills it from 0 to 1, when the attack lands.</summary>
    public struct Marker
    {
        public Vector3 Centre;
        public float HalfX, HalfZ;
        public bool Round;
        public float Level;
    }

    public static class HazardMath
    {
        // The rider's body above the wheels, a little slimmer than the real capsule so that grazes stay near misses.
        public const float RiderLow = 0.3f, RiderHigh = 1.3f, RiderRadius = 0.26f;
        /// <summary>The narrowest way through that counts as clear.</summary>
        public const float MinLane = 1.4f;
        /// <summary>A plain ollie clears anything whose top is below this.</summary>
        public const float JumpTop = 0.4f;
        const float WindowZ = 3f;

        /// <summary>Gap between the rider standing at feet and the danger; 0 or less is contact.</summary>
        public static float Distance(Vector3 feet, in Danger d)
        {
            Vector3 low = feet + new Vector3(0f, RiderLow, 0f), high = feet + new Vector3(0f, RiderHigh, 0f);
            if (d.RingRadius > 0f)
            {
                float dx = feet.x - d.A.x, dz = feet.z - d.A.z;
                float side = Mathf.Sqrt(dx * dx + dz * dz) - d.RingRadius;
                float rise = d.A.y < low.y ? low.y - d.A.y : d.A.y > high.y ? d.A.y - high.y : 0f;
                return Mathf.Sqrt(side * side + rise * rise) - d.Radius - RiderRadius;
            }
            return SegmentDistance(low, high, d.A, d.B) - d.Radius - RiderRadius;
        }

        /// <summary>Shortest distance between segments p-q and a-b.</summary>
        public static float SegmentDistance(Vector3 p, Vector3 q, Vector3 a, Vector3 b)
        {
            Vector3 u = q - p, v = b - a, w = p - a;
            float uu = Vector3.Dot(u, u), vv = Vector3.Dot(v, v), uv = Vector3.Dot(u, v);
            float uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w);
            float det = uu * vv - uv * uv;
            float s = det > 1e-6f ? Mathf.Clamp01((uv * vw - vv * uw) / det) : 0f;
            float t = vv > 1e-6f ? Mathf.Clamp01((uv * s + vw) / vv) : 0f;
            // The best s for that t; it only moves when t was clamped or the segments are parallel.
            s = uu > 1e-6f ? Mathf.Clamp01((uv * t - uw) / uu) : 0f;
            return (p + u * s - (a + v * t)).magnitude;
        }

        /// <summary>
        /// Widest strip across the spot that a rolling rider could take right now without a jump, looking at each stretch
        /// of road on its own. Things that a plain ollie clears, and things overhead, do not block.
        /// </summary>
        public static float WidestLane(IReadOnlyList<Danger> dangers, float halfWidth)
        {
            float worst = 2f * halfWidth;
            var blocks = new List<Vector2>();
            for (int i = 0; i < dangers.Count; i++)
            {
                if (!Blocks(dangers[i])) continue;
                blocks.Clear();
                for (int j = 0; j < dangers.Count; j++)
                    if (Blocks(dangers[j]) && Mathf.Abs(dangers[j].Middle.z - dangers[i].Middle.z) <= WindowZ)
                    {
                        var d = dangers[j];
                        blocks.Add(new Vector2(Mathf.Min(d.A.x, d.B.x) - d.Radius, Mathf.Max(d.A.x, d.B.x) + d.Radius));
                    }
                blocks.Sort((m, n) => m.x.CompareTo(n.x));
                float free = 0f, edge = -halfWidth;
                foreach (var block in blocks)
                {
                    free = Mathf.Max(free, Mathf.Min(block.x, halfWidth) - edge);
                    edge = Mathf.Max(edge, block.y);
                }
                worst = Mathf.Min(worst, Mathf.Max(free, halfWidth - edge));
            }
            return worst;
        }

        static bool Blocks(in Danger d) =>
            d.Live && Mathf.Max(d.A.y, d.B.y) + d.Radius > JumpTop
                   && Mathf.Min(d.A.y, d.B.y) - d.Radius < RiderHigh + RiderRadius;
    }
}
