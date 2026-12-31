using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.Board
{
    public struct RailPoint
    {
        public Vector3 Point;
        /// <summary>Unit vector from the first point toward the last.</summary>
        public Vector3 Tangent;
        /// <summary>Metres from the first point, along the line.</summary>
        public float Along;
        /// <summary>Metres from the query point to the line.</summary>
        public float Separation;
    }

    public static class RailMath
    {
        const float MinSegment = 1e-4f;

        public static float Length(IReadOnlyList<Vector3> points)
        {
            float total = 0f;
            if (points == null) return total;
            for (int i = 1; i < points.Count; i++) total += Vector3.Distance(points[i - 1], points[i]);
            return total;
        }

        /// <summary>False when the line has no usable segment.</summary>
        public static bool Closest(IReadOnlyList<Vector3> points, Vector3 position, out RailPoint result)
        {
            result = default;
            if (points == null) return false;
            bool found = false;
            float best = float.MaxValue, walked = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                Vector3 a = points[i - 1], ab = points[i] - points[i - 1];
                float length = ab.magnitude;
                if (length < MinSegment) continue;
                Vector3 tangent = ab / length;
                float t = Mathf.Clamp(Vector3.Dot(position - a, tangent), 0f, length);
                Vector3 p = a + tangent * t;
                float sqr = (position - p).sqrMagnitude;
                if (sqr < best)
                {
                    best = sqr;
                    found = true;
                    result.Point = p;
                    result.Tangent = tangent;
                    result.Along = walked + t;
                }
                walked += length;
            }
            if (found) result.Separation = Mathf.Sqrt(best);
            return found;
        }

        /// <summary>The direction along the line with its corners rounded off over a reach either side.</summary>
        public static Vector3 SmoothTangent(IReadOnlyList<Vector3> points, float along, float reach)
        {
            if (!PointAt(points, along, out _, out Vector3 sharp)) return sharp;
            PointAt(points, along - reach, out Vector3 before, out _);
            PointAt(points, along + reach, out Vector3 after, out _);
            Vector3 across = after - before;
            return across.sqrMagnitude > MinSegment ? across.normalized : sharp;
        }

        /// <summary>
        /// Whether this line carries on from the end of another in the direction of travel. Gives the end to start from
        /// and which way to follow it.
        /// </summary>
        public static bool ContinuesFrom(IReadOnlyList<Vector3> points, Vector3 end, Vector3 travel, float reach, out float along, out int direction)
        {
            along = 0f;
            direction = 1;
            float length = Length(points);
            if (length < 0.3f) return false;
            float best = reach;
            bool found = false;
            for (int way = 1; way >= -1; way -= 2)
            {
                float from = way > 0 ? 0f : length;
                PointAt(points, from, out Vector3 start, out Vector3 tangent);
                float gap = Vector3.Distance(start, end);
                if (gap >= best || Vector3.Dot(tangent * way, travel) < 0.7f) continue;
                best = gap;
                along = from;
                direction = way;
                found = true;
            }
            return found;
        }

        /// <summary>The point a distance along the line, clamped to its ends.</summary>
        public static bool PointAt(IReadOnlyList<Vector3> points, float along, out Vector3 point, out Vector3 tangent)
        {
            point = Vector3.zero;
            tangent = Vector3.forward;
            if (points == null) return false;
            bool found = false;
            float left = Mathf.Max(0f, along);
            for (int i = 1; i < points.Count; i++)
            {
                Vector3 ab = points[i] - points[i - 1];
                float length = ab.magnitude;
                if (length < MinSegment) continue;
                found = true;
                tangent = ab / length;
                if (left <= length)
                {
                    point = points[i - 1] + tangent * left;
                    return true;
                }
                left -= length;
                point = points[i];
            }
            return found;
        }
    }
}
