using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>A point on the outer edge of something built, in district space.</summary>
    internal struct BorderPoint
    {
        /// <summary>Position.y is the level the land beside it should meet.</summary>
        public Vector3 Position, Outward, Along;
        public EdgeKind Kind;
        /// <summary>-1 left of the way, 1 right of it.</summary>
        public float Side, Z;
        public int Module;
    }

    /// <summary>Walks the outline of every module: the lines scenery is laid out along, and what the land meets.</summary>
    internal static class Border
    {
        public const float Step = 1f;

        /// <summary>How far an edge reaches out, and how high its outside stands above the lane.</summary>
        static Vector2 Outline(RouteModule m, EdgeKind kind, float z, float fade)
        {
            switch (kind)
            {
                case EdgeKind.Bank: return new Vector2(4.07f, 0.9f * fade);
                case EdgeKind.Quarter: return new Vector2(3.74f, 2.06f * fade);
                case EdgeKind.Wall: return new Vector2(5.8f, 5.6f * fade);
                case EdgeKind.Terrace: return new Vector2(4f, m.TerraceRaise(z));
                case EdgeKind.Lip: return new Vector2(1.5f, 0f);
                case EdgeKind.Parapet: return new Vector2(0.74f, 0f);
                case EdgeKind.Curb: return new Vector2(0.5f, 0.05f);
                case EdgeKind.Fence: return new Vector2(0.34f, 0f);
                default: return Vector2.zero;
            }
        }

        /// <summary>One line per unbroken stretch and side. Outer lines are those with nothing of the module beyond them.</summary>
        public static void Trace(DistrictPlan plan, List<List<BorderPoint>> outer, List<BorderPoint> all)
        {
            for (int i = 0; i < plan.Modules.Count; i++)
            {
                var m = plan.Modules[i];
                if (m.IsHub) { TraceHub(plan, m, outer, all); continue; }
                for (int s = 0; s < m.Strips.Count; s++)
                    foreach (float side in new[] { -1f, 1f })
                        TraceStrip(m, s, side, outer, all);
            }
            TraceEnd(plan.Modules[0], 0f, outer, all);
            TraceEnd(plan.Modules[plan.Modules.Count - 1], 1f, outer, all);
        }

        /// <summary>Across the road behind the start and past the exit.</summary>
        static void TraceEnd(RouteModule m, float at, List<List<BorderPoint>> outer, List<BorderPoint> all)
        {
            if (m.IsHub) return;
            float z = at * m.Length, half = m.Main.Half.At(z) + 5f, sign = at > 0f ? 1f : -1f;
            Vector3 outward = m.DirectionAt(z) * sign, along = new Vector3(-outward.z, 0f, outward.x);
            var line = new List<BorderPoint>();
            for (float t = -half; t <= half; t += Step)
            {
                var p = new BorderPoint
                {
                    Position = m.ToDistrict(new Vector3(t * -sign, m.HeightAt(z), z)) + outward * 0.8f, Outward = outward, Along = along,
                    Kind = EdgeKind.Curb, Side = 1f, Z = z, Module = m.Index
                };
                line.Add(p); all.Add(p);
            }
            outer.Add(line);
        }

        static void TraceStrip(RouteModule m, int index, float side, List<List<BorderPoint>> outer, List<BorderPoint> all)
        {
            var strip = m.Strips[index];
            var kind = side < 0f ? strip.Left : strip.Right;
            bool before = side < 0f ? m.LeftJoinsBefore : m.RightJoinsBefore, after = side < 0f ? m.LeftJoinsAfter : m.RightJoinsAfter;
            for (int d = 0; d < strip.Decks.Count; d++)
            {
                var deck = strip.Decks[d];
                float z0 = deck[0].x, z1 = deck[deck.Length - 1].x;
                bool fadeIn = d > 0 || index > 0 || !before, fadeOut = d < strip.Decks.Count - 1 || index > 0 || !after;
                List<BorderPoint> line = null;
                int n = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / Step));
                for (int k = 0; k <= n; k++)
                {
                    float z = Mathf.Lerp(z0, z1, k / (float)n);
                    float fade = (fadeIn ? Mathf.SmoothStep(0f, 1f, (z - z0) / 5f) : 1f) * (fadeOut ? Mathf.SmoothStep(0f, 1f, (z1 - z) / 5f) : 1f);
                    Vector2 rim = strip.Point(z, side), out_ = Outline(m, kind, z, fade);
                    float x = rim.x + side * out_.x, y = rim.y + out_.y;
                    if (strip.Section == SectionKind.Tube)
                    {
                        // Half sunk: the land comes up to its waist.
                        float e = strip.Rise(z), radius = strip.Half.At(z) * 0.85f;
                        x = strip.Centre.At(z) + side * Mathf.Lerp(strip.Half.At(z), radius + 0.7f, e);
                        y = strip.ProfileAt(z) + e * radius * 0.9f;
                    }
                    bool outside = true;
                    foreach (var other in m.Strips)
                        if (other != strip && z >= other.Start - 1f && z <= other.End + 1f && (other.Centre.At(z) - strip.Centre.At(z)) * side > 0.5f) outside = false;
                    Vector3 along = m.DirectionAt(z), outward = new Vector3(along.z, 0f, -along.x) * side;
                    var p = new BorderPoint { Position = m.ToDistrict(new Vector3(x, y, z)), Outward = outward, Along = along, Kind = kind, Side = side, Z = z, Module = m.Index };
                    all.Add(p);
                    if (!outside) { line = null; continue; }
                    if (line == null) outer.Add(line = new List<BorderPoint>());
                    line.Add(p);
                }
            }
        }

        static void TraceHub(DistrictPlan plan, RouteModule m, List<List<BorderPoint>> outer, List<BorderPoint> all)
        {
            float half = m.HubHalf, reach = half + 3.8f;
            for (int q = 0; q < 4; q++)
            {
                // 0 right, 1 back, 2 left, 3 front, as ModuleShaper builds them.
                bool entry = q == 1 && m.Index > 0, exit = m.Index + 1 < plan.Modules.Count && q == (m.Turn == 0 ? 3 : m.Turn > 0 ? 0 : 2);
                bool open = entry || exit;
                float mouth = entry ? m.EntryHalf : m.ExitHalf;
                List<BorderPoint> line = null;
                for (float t = -reach; t <= reach + 0.01f; t += Step)
                {
                    if (open && Mathf.Abs(t) < mouth + 4.5f) { line = null; continue; }
                    float o = open ? half : reach, y = open ? 0f : 2.06f;
                    Vector3 local = q == 0 ? new Vector3(o, y, t + half) : q == 1 ? new Vector3(t, y, half - o) : q == 2 ? new Vector3(-o, y, t + half) : new Vector3(t, y, half + o);
                    Vector3 face = q == 0 ? Vector3.right : q == 1 ? Vector3.back : q == 2 ? Vector3.left : Vector3.forward;
                    Vector3 origin = m.ToDistrict(Vector3.zero), outward = m.ToDistrict(face) - origin;
                    var p = new BorderPoint
                    {
                        Position = m.ToDistrict(local), Outward = outward, Along = new Vector3(-outward.z, 0f, outward.x), Kind = open ? EdgeKind.Curb : EdgeKind.Quarter,
                        Side = q == 0 || q == 3 ? 1f : -1f, Z = Mathf.Clamp(t + half, 0f, m.Length), Module = m.Index
                    };
                    all.Add(p);
                    if (line == null) outer.Add(line = new List<BorderPoint>());
                    line.Add(p);
                }
            }
        }
    }
}
