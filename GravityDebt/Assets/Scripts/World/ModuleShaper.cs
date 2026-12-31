using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>The geometry of one module in module space, plus its grind lines.</summary>
    public sealed class ModuleShape
    {
        readonly Func<Vector3, Vector3> warp;
        /// <summary>For physics only. Curves here are cut finer than the facets drawn over them, so wheels roll smoothly.</summary>
        public readonly MeshBuilder Solid, SolidWater;
        /// <summary>Drawn but not collided with.</summary>
        public readonly Dictionary<Surface, MeshBuilder> Visual = new Dictionary<Surface, MeshBuilder>();
        public readonly List<Vector3[]> GrindLines = new List<Vector3[]>();

        readonly Func<Vector3, float> wear;

        public ModuleShape(Func<Vector3, Vector3> warp = null, Func<Vector3, float> wear = null)
        {
            this.warp = warp;
            this.wear = wear;
            Solid = new MeshBuilder { Warp = warp };
            SolidWater = new MeshBuilder { Warp = warp };
        }

        public MeshBuilder VisualOf(Surface s)
        {
            if (Visual.TryGetValue(s, out var builder)) return builder;
            // The shader varies wide floors by itself; a tint per facet would show as big squares there.
            float spread = s == Surface.Ground || s == Surface.Water ? 0f : s == Surface.Ramp || s == Surface.Glow || s == Surface.Rail ? 0.15f
                : s == Surface.Timber || s == Surface.Masonry ? 0.8f : 0.4f;
            return Visual[s] = new MeshBuilder { Warp = warp, TintSpread = spread, Wear = s == Surface.Ground ? wear : null };
        }

        public void Grind(IReadOnlyList<Vector3> line)
        {
            var points = new Vector3[line.Count];
            for (int i = 0; i < points.Length; i++) points[i] = warp != null ? warp(line[i]) : line[i];
            GrindLines.Add(points);
        }

        /// <summary>The same shape for the eye and for physics.</summary>
        public void Both(Surface surface, Action<MeshBuilder> draw) { draw(VisualOf(surface)); draw(Solid); }
    }

    /// <summary>
    /// Turns a planned module into triangles, working in unrolled space; the builders bend every point into place.
    /// Seams are level across and at the planned height.
    /// </summary>
    public static partial class ModuleShaper
    {
        const float SolidDepth = 1f;

        public static ModuleShape Shape(DistrictPlan plan, RouteModule m)
        {
            if (m.IsHub)
            {
                var hub = new ModuleShape(null, p => Wear(m, p));
                var previous = m.Index > 0 ? plan.Modules[m.Index - 1] : null;
                var next = m.Index + 1 < plan.Modules.Count ? plan.Modules[m.Index + 1] : null;
                ShapeHub(hub, m, previous, next);
                foreach (var feature in m.Features) ShapeFeature(hub, m, feature);
                return hub;
            }

            var shape = new ModuleShape(m.Bends.Count == 0 ? (Func<Vector3, Vector3>)null : m.Curl, p => Wear(m, p));
            for (int i = 0; i < m.Strips.Count; i++)
            {
                var strip = m.Strips[i];
                if (strip.Section == SectionKind.Tube) { ShapeTube(shape, m, strip); continue; }
                for (int d = 0; d < strip.Decks.Count; d++) ShapeDeck(shape, m, strip, d);
                ShapeEdge(shape, m, strip, i, strip.Left, -1f);
                ShapeEdge(shape, m, strip, i, strip.Right, 1f);
            }
            foreach (var flight in m.Flights) ShapeFlight(shape, m, flight);
            foreach (var feature in m.Features) ShapeFeature(shape, m, feature);
            Dress(shape, m);
            return shape;
        }

        // ---- wear ----

        /// <summary>
        /// Where feet and wheels have worn the ground: a wandering path down open country, dirt gathered along the
        /// edges of paving. It fades to the same value at every seam.
        /// </summary>
        static float Wear(RouteModule m, Vector3 p)
        {
            if (m.IsHub)
            {
                float side = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z - m.HubHalf)) / m.HubHalf;
                return 0.62f * Mathf.InverseLerp(0.72f, 1f, side) + 0.3f * Mathf.PerlinNoise(p.x * 0.11f + m.Index * 7f, p.z * 0.11f);
            }
            float centre = 0f, half = 6f, best = float.MaxValue;
            foreach (var strip in m.Strips)
            {
                float c = strip.Centre.At(p.z), off = Mathf.Abs(p.x - c);
                if (off < best) { best = off; centre = c; half = strip.Half.At(p.z); }
            }
            float seam = Mathf.Clamp01(Mathf.Min(p.z, m.Length - p.z) / 9f), x = p.x - centre;
            float edge = Mathf.InverseLerp(0.7f, 1f, Mathf.Abs(x) / half);
            if (m.Look != Look.Earth) return 0.62f * edge + 0.28f * seam * Mathf.PerlinNoise(p.x * 0.13f + m.Index * 5f, p.z * 0.09f);
            float path = half * 0.34f * seam * Mathf.Sin(p.z * 0.085f + m.Index * 1.9f), wide = Mathf.Lerp(1.7f, 2.6f, Mathf.InverseLerp(5f, 14f, half));
            return Mathf.Max(0.95f * Mathf.Clamp01(1.5f - Mathf.Abs(x - path) / wide), 0.45f * edge);
        }

        // ---- sampling ----

        /// <summary>Row positions along a deck: its own points, thinned below min and filled in above max.</summary>
        static List<float> Rows(Vector2[] deck, float from, float to, float min, float max)
        {
            var rows = new List<float> { from };
            void Add(float z)
            {
                float last = rows[rows.Count - 1];
                int n = Mathf.Max(1, Mathf.CeilToInt((z - last) / max - 0.01f));
                for (int k = 1; k <= n; k++) rows.Add(k == n ? z : Mathf.Lerp(last, z, k / (float)n));
            }
            foreach (var p in deck)
                if (p.x > from + 0.01f && p.x < to - min * 0.5f && p.x - rows[rows.Count - 1] >= min) Add(p.x);
            Add(to);
            return rows;
        }

        static bool IsPlain(RouteModule m, Strip strip) =>
            m.Bends.Count == 0 && strip.Reliefs.Count == 0 && strip.Section == SectionKind.Flat && strip.Half.Constant && strip.Centre.Constant;

        static List<float> SolidRows(RouteModule m, Strip strip, Vector2[] deck, float from, float to) =>
            Rows(deck, from, to, 0.3f, IsPlain(m, strip) ? 6f : 0.8f);

        static List<float> FacetRows(RouteModule m, Vector2[] deck, float from, float to) =>
            m.Look == Look.Timber ? Rows(deck, from, to, 0.7f, 0.95f) : Rows(deck, from, to, 1.1f, 2.3f);

        /// <summary>Column positions from -1 to 1. Pipe walls are cut at even angles.</summary>
        static List<float> Columns(Strip strip, float step, int wall)
        {
            var u = new List<float>();
            float width = strip.Half.Max * 2f;
            if (strip.Section == SectionKind.Pipe)
            {
                float flat = Strip.PipeFlat(1f), sweep = Strip.PipeDegrees * Mathf.Deg2Rad;
                for (int i = wall; i > 0; i--) u.Add(-flat - (1f - flat) * Mathf.Sin(sweep * i / wall) / Mathf.Sin(sweep));
                int mid = Mathf.Max(2, Mathf.CeilToInt(width * flat / step));
                for (int i = 0; i <= mid; i++) u.Add(Mathf.Lerp(-flat, flat, i / (float)mid));
                for (int i = 1; i <= wall; i++) u.Add(flat + (1f - flat) * Mathf.Sin(sweep * i / wall) / Mathf.Sin(sweep));
                return u;
            }
            int n = Mathf.Max(1, Mathf.CeilToInt(width / step));
            for (int i = 0; i <= n; i++) u.Add(i * 2f / n - 1f);
            return u;
        }

        static Vector3 At(Strip strip, float z, float u, float drop = 0f)
        {
            Vector2 p = strip.Point(z, u);
            return new Vector3(p.x, p.y - drop, z);
        }

        /// <summary>A repeatable -1..1 for roughening rock.</summary>
        static float Jitter(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)a * 374761393u + (uint)b * 668265263u + (uint)c * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 32767.5f - 1f;
            }
        }

        // ---- decks ----

        static Surface TopOf(RouteModule m, Strip strip)
        {
            if (m.Kind == ModuleKind.GlassPipe) return Surface.Glass;
            if (m.Look == Look.Timber) return Surface.Timber;
            return strip.Section == SectionKind.Pipe ? Surface.Ramp : Surface.Ground;
        }

        static void ShapeDeck(ModuleShape s, RouteModule m, Strip strip, int index)
        {
            var deck = strip.Decks[index];
            float z0 = deck[0].x, z1 = deck[deck.Length - 1].x;
            bool shaped = strip.Reliefs.Count > 0 || strip.Section != SectionKind.Flat;
            var top = s.VisualOf(TopOf(m, strip));
            var fine = Columns(strip, shaped ? 0.8f : 1000f, 12);
            var coarse = Columns(strip, m.Look == Look.Timber && !shaped ? 5f : 2f, 6);

            void Sheets(float from, float to, float left, float right)
            {
                // Left and right are x limits, for ground that runs beside steps; NaN means the full width.
                float U(float z, float u)
                {
                    if (float.IsNaN(left)) return u;
                    float half = strip.Half.At(z);
                    float a = float.IsNegativeInfinity(left) ? -1f : left / half, b = float.IsPositiveInfinity(right) ? 1f : right / half;
                    return Mathf.Lerp(a, b, (u + 1f) * 0.5f);
                }
                var rows = SolidRows(m, strip, deck, from, to);
                s.Solid.Sheet(rows.Count, fine.Count, (r, c) => At(strip, rows[r], U(rows[r], fine[c])));
                var facets = FacetRows(m, deck, from, to);
                top.Sheet(facets.Count, coarse.Count, (r, c) => At(strip, facets[r], U(facets[r], coarse[c])));
            }

            float at = z0;
            if (strip == m.Main)
                foreach (var flight in m.Flights)
                {
                    float cut = flight.Start - 1f, resume = flight.End + 1f;
                    Sheets(at, cut, float.NaN, float.NaN);
                    Sheets(cut, resume, float.NegativeInfinity, -m.FlightHalf);
                    Sheets(cut, resume, m.FlightHalf, float.PositiveInfinity);
                    at = resume;
                }
            Sheets(at, z1, float.NaN, float.NaN);

            // Sides and underside for physics: a plain slab.
            var solid = SolidRows(m, strip, deck, z0, z1);
            for (int i = 1; i < solid.Count; i++)
            {
                foreach (float side in new[] { -1f, 1f })
                    s.Solid.Quad(At(strip, solid[i - 1], side), At(strip, solid[i], side), At(strip, solid[i], side, SolidDepth), At(strip, solid[i - 1], side, SolidDepth), Vector3.right * side);
                s.Solid.Quad(At(strip, solid[i - 1], -1f, SolidDepth), At(strip, solid[i], -1f, SolidDepth), At(strip, solid[i], 1f, SolidDepth), At(strip, solid[i - 1], 1f, SolidDepth), Vector3.down);
            }
            s.Solid.Quad(At(strip, z0, -1f), At(strip, z0, 1f), At(strip, z0, 1f, SolidDepth), At(strip, z0, -1f, SolidDepth), Vector3.back);
            s.Solid.Quad(At(strip, z1, -1f), At(strip, z1, 1f), At(strip, z1, 1f, SolidDepth), At(strip, z1, -1f, SolidDepth), Vector3.forward);

            if (m.Kind == ModuleKind.Rooftops && m.Look != Look.Earth) ShapeBuilding(s, m, strip, z0, z1);
            else if (m.Look == Look.Earth) ShapeBelly(s, m, strip, z0, z1);
            else ShapeSlab(s, m, strip, z0, z1);

            if (m.Kind == ModuleKind.Water)
            {
                float from = 9f, to = m.Length - 4f;
                Vector3 W(float z, float side) => new Vector3(side * strip.Half.At(z), m.WaterLevel, z);
                var rows = new List<float>();
                for (int i = 0; i <= 16; i++) rows.Add(Mathf.Lerp(from, to, i / 16f));
                s.VisualOf(Surface.Water).Sheet(rows.Count, 7, (r, c) => W(rows[r], c / 3f - 1f));
                s.SolidWater.Sheet(rows.Count, 2, (r, c) => W(rows[r], c * 2f - 1f));
            }
        }

        /// <summary>How far down something may hang without reaching a lower piece of the route.</summary>
        static float Hang(RouteModule m, float wish) => Mathf.Clamp(wish, 0.3f, Mathf.Max(0.3f, m.RoomBelow - 6f));

        /// <summary>Stone, timber or metal deck: side walls in courses, a flat underside, and trimmings for its material.</summary>
        static void ShapeSlab(ModuleShape s, RouteModule m, Strip strip, float z0, float z1)
        {
            bool timber = m.Look == Look.Timber, neon = m.Look == Look.Neon;
            bool raised = strip != m.Main || m.Kind == ModuleKind.BridgeSpan;
            float depth = timber ? 0.35f : neon ? 0.6f : Hang(m, raised ? 1.1f : 3f);
            var surface = timber ? Surface.Timber : neon ? Surface.Edge : Surface.Masonry;
            var rows = Rows(Array.Empty<Vector2>(), z0, z1, 1f, 2f);
            var wall = s.VisualOf(surface);
            foreach (float side in new[] { -1f, 1f })
                Courses(wall, rows, z => At(strip, z, side), depth, timber || neon ? 1 : 4, Vector3.right * side);
            if (strip.Section == SectionKind.Pipe)
            {
                // The underside follows the pipe. Its collider is flat from lip to lip though, so a lattice there shows
                // the rider what they would bump into while letting the sky through.
                var under = Columns(strip, 2f, 4);
                wall.Sheet(rows.Count, under.Count, (r, c) => At(strip, rows[r], under[c], depth), true);
                var lath = s.VisualOf(neon ? Surface.Glow : Surface.Timber);
                foreach (float k in new[] { 0.2f, 0.4f, 0.6f, 0.8f })
                    lath.Bar(rows.ConvertAll(z => Vector3.Lerp(At(strip, z, -1f, SolidDepth), At(strip, z, 1f, SolidDepth), k)), 0.035f);
                for (int i = 1; i < rows.Count - 1; i++)
                    if (At(strip, rows[i], 1f).y - strip.ProfileAt(rows[i]) > 3.5f) lath.Bar(new[] { At(strip, rows[i], -1f, SolidDepth), At(strip, rows[i], 1f, SolidDepth) }, 0.05f);
            }
            else wall.Sheet(rows.Count, 2, (r, c) => At(strip, rows[r], c * 2f - 1f, depth), true);
            CapEnds(wall, strip, z0, z1, depth);

            float hang = Hang(m, 11f);
            if (neon)
            {
                foreach (float side in new[] { -1f, 1f })
                    s.VisualOf(Surface.Glow).Bar(rows.ConvertAll(z => At(strip, z, side, 0.3f) + Vector3.right * side * 0.06f), 0.07f);
            }
            else if (timber)
            {
                foreach (float side in new[] { -1f, 1f })
                    wall.Bar(rows.ConvertAll(z => At(strip, z, side, 0.3f) - Vector3.right * side * 0.12f), 0.17f);
                // Trestles: two raked legs, a cap and a brace.
                for (float z = z0 + 2.5f; z < z1 - 1f && strip.Section != SectionKind.Pipe; z += 7f)
                {
                    Vector3 a = At(strip, z, -1f, 0.5f), b = At(strip, z, 1f, 0.5f);
                    wall.Bar(new[] { a, b }, 0.15f);
                    if (hang < 2f) continue;
                    float leg = hang * (0.8f + 0.2f * Jitter(m.Index, (int)z, 1));
                    Vector3 fa = a + new Vector3(-0.7f, -leg, 0f), fb = b + new Vector3(0.7f, -leg, 0f);
                    wall.Bar(new[] { a, fa }, 0.16f); wall.Bar(new[] { b, fb }, 0.16f);
                    wall.Bar(new[] { Vector3.Lerp(a, fa, 0.15f), Vector3.Lerp(b, fb, 0.6f) }, 0.09f);
                    wall.Bar(new[] { Vector3.Lerp(b, fb, 0.15f), Vector3.Lerp(a, fa, 0.6f) }, 0.09f);
                }
            }
            else if ((m.Kind == ModuleKind.BridgeSpan || m.Kind == ModuleKind.Battlement) && hang > 3f)
                for (float z = z0 + 9f; z < z1 - 6f; z += 15f)
                    BlockPillar(wall, At(strip, z, 0f, depth), strip.Half.At(z) - 0.4f, 1.3f, hang);
        }

        /// <summary>Stone courses under an edge, joints staggered row by row.</summary>
        static void Courses(MeshBuilder wall, List<float> rows, Func<float, Vector3> top, float depth, int courses, Vector3 facing)
        {
            for (int v = 0; v < courses; v++)
            {
                float d0 = depth * v / courses, d1 = depth * (v + 1) / courses, from = rows[0];
                for (int i = 1; i <= rows.Count; i++)
                {
                    float to = i == rows.Count ? rows[i - 1] : (v & 1) == 0 ? rows[i] : (rows[i - 1] + rows[i]) * 0.5f;
                    if (to - from < 1e-3f) continue;
                    Vector3 a = top(from), b = top(to);
                    wall.Quad(a + Vector3.down * d0, b + Vector3.down * d0, b + Vector3.down * d1, a + Vector3.down * d1, facing);
                    from = to;
                }
            }
        }

        static void CapEnds(MeshBuilder wall, Strip strip, float z0, float z1, float depth)
        {
            wall.Quad(At(strip, z0, -1f), At(strip, z0, 1f), At(strip, z0, 1f, depth), At(strip, z0, -1f, depth), Vector3.back);
            wall.Quad(At(strip, z1, -1f), At(strip, z1, 1f), At(strip, z1, 1f, depth), At(strip, z1, -1f, depth), Vector3.forward);
        }

        static void BlockPillar(MeshBuilder wall, Vector3 top, float halfX, float halfZ, float height)
        {
            Vector3 P(float x, float z, float y) => top + new Vector3(x * halfX, -y, z * halfZ);
            void Face(float xa, float za, float xb, float zb, Vector3 facing) =>
                wall.Blocks(P(xa, za, 0f), P(xb, zb, 0f), P(xb * 0.9f, zb * 0.9f, height), P(xa * 0.9f, za * 0.9f, height), facing, 1.1f, 1.7f);
            Face(-1f, -1f, 1f, -1f, Vector3.back); Face(-1f, 1f, 1f, 1f, Vector3.forward);
            Face(-1f, -1f, -1f, 1f, Vector3.left); Face(1f, -1f, 1f, 1f, Vector3.right);
        }

        /// <summary>Loose rock and earth hanging under a natural strip.</summary>
        static void ShapeBelly(ModuleShape s, RouteModule m, Strip strip, float z0, float z1)
        {
            var rows = Rows(Array.Empty<Vector2>(), z0, z1, 1f, 3f);
            float most = Hang(m, 2.2f + strip.Half.Max * 0.45f);
            Vector3 P(int r, int c)
            {
                float z = rows[r], side = c < 3 ? -1f : 1f;
                int k = c < 3 ? c : 5 - c;      // 0 rim, 1 shoulder, 2 keel
                var rim = At(strip, z, side);
                if (k == 0) return rim;
                float half = strip.Half.At(z), centre = strip.Centre.At(z), rough = Jitter(m.Index, r, c);
                float x = centre + side * half * (k == 1 ? 0.9f + 0.06f * rough : 0.42f + 0.16f * rough);
                float lowest = Mathf.Min(rim.y, strip.ProfileAt(z));
                float y = lowest - most * (k == 1 ? 0.38f + 0.1f * rough : 0.82f + 0.18f * rough) - (k == 1 ? 0f : 0.5f);
                return new Vector3(x, y, z);
            }
            var rock = s.VisualOf(Surface.Masonry);
            rock.Sheet(rows.Count, 6, P, true);
            foreach (int r in new[] { 0, rows.Count - 1 })
            {
                Vector3 facing = r == 0 ? Vector3.back : Vector3.forward;
                rock.Quad(P(r, 0), P(r, 5), P(r, 4), P(r, 1), facing);
                rock.Quad(P(r, 1), P(r, 4), P(r, 3), P(r, 2), facing);
            }
        }

        /// <summary>A block-stone house under a roof, windows and all.</summary>
        static void ShapeBuilding(ModuleShape s, RouteModule m, Strip strip, float z0, float z1)
        {
            float height = Hang(m, 22f), low = Mathf.Min(strip.ProfileAt(z0), strip.ProfileAt(z1)), half = strip.Half.At((z0 + z1) * 0.5f);
            var trim = s.VisualOf(Surface.Edge);
            var rows = Rows(Array.Empty<Vector2>(), z0, z1, 1f, 2.3f);
            foreach (float side in new[] { -1f, 1f }) Courses(trim, rows, z => At(strip, z, side), 0.8f, 1, Vector3.right * side);
            CapEnds(trim, strip, z0, z1, 0.8f);
            var wall = s.VisualOf(m.Look == Look.Neon ? Surface.Edge : Surface.Masonry);
            float x = Mathf.Min(half, Mathf.Min(strip.Half.At(z0), strip.Half.At(z1))) - 0.35f, a = z0 + 0.35f, b = z1 - 0.35f, y = low - 0.7f;
            Vector3 C(float cx, float cz, float drop) => new Vector3(cx, y - drop, cz);
            void Face(float xa, float za, float xb, float zb, Vector3 facing)
            {
                wall.Blocks(C(xa, za, 0f), C(xb, zb, 0f), C(xb, zb, height), C(xa, za, height), facing, 1.5f, 2.4f, 0.1f);
                float length = new Vector2(xb - xa, zb - za).magnitude;
                int panes = Mathf.Max(1, Mathf.FloorToInt(length / 3.4f));
                for (float drop = 2.6f; drop < height - 3f; drop += 4.2f)
                    for (int i = 0; i < panes; i++)
                    {
                        if (Jitter(m.Index, (int)(drop * 10f) + (int)facing.x * 7, i + (int)facing.z * 31) < -0.35f) continue;
                        float k = (i + 0.5f) / panes, w = 0.6f / length;
                        Vector3 p = Vector3.Lerp(C(xa, za, drop), C(xb, zb, drop), k - w) + facing * 0.13f, q = Vector3.Lerp(C(xa, za, drop), C(xb, zb, drop), k + w) + facing * 0.13f;
                        s.VisualOf(Surface.Gate).Quad(p, q, q + Vector3.down * 1.7f, p + Vector3.down * 1.7f, facing);
                    }
            }
            Face(-x, a, x, a, Vector3.back); Face(-x, b, x, b, Vector3.forward);
            Face(-x, a, -x, b, Vector3.left); Face(x, a, x, b, Vector3.right);
        }

        /// <summary>A pipe that closes to all but a slot overhead.</summary>
        static void ShapeTube(ModuleShape s, RouteModule m, Strip strip)
        {
            const float shell = 0.6f;
            var deck = strip.Decks[0];
            float z0 = deck[0].x, z1 = deck[deck.Length - 1].x;
            Vector3 Outer(float z, float u)
            {
                float e = strip.Rise(z), a = u * Mathf.PI * Strip.TubeSweep;
                return At(strip, z, u) + Vector3.Lerp(Vector3.down * SolidDepth, new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0f) * shell, e);
            }
            void Draw(MeshBuilder inside, MeshBuilder outside, List<float> rows, List<float> u)
            {
                inside.Sheet(rows.Count, u.Count, (r, c) => At(strip, rows[r], u[c]));
                outside.Sheet(rows.Count, u.Count, (r, c) => Outer(rows[r], u[c]), true);
                outside.Sheet(rows.Count, 2, (r, c) => c == 0 ? Outer(rows[r], -1f) : At(strip, rows[r], -1f));
                outside.Sheet(rows.Count, 2, (r, c) => c == 0 ? At(strip, rows[r], 1f) : Outer(rows[r], 1f));
                foreach (float z in new[] { z0, z1 })
                    outside.Quad(At(strip, z, -1f), At(strip, z, 1f), Outer(z, 1f), Outer(z, -1f), z == z0 ? Vector3.back : Vector3.forward);
            }
            Draw(s.Solid, s.Solid, SolidRows(m, strip, deck, z0, z1), Columns(strip, strip.Half.Max * 2f / 36f, 0));
            Draw(s.VisualOf(Surface.Ramp), s.VisualOf(Surface.Masonry), Rows(deck, z0, z1, 1.1f, 2.6f), Columns(strip, strip.Half.Max * 2f / 16f, 0));

            // Both lips of the slot can be ground, and hoops hold it together.
            foreach (float side in new[] { -1f, 1f })
            {
                var lip = new List<Vector3>();
                for (float z = z0 + strip.SectionEase; z <= z1 - strip.SectionEase; z += 1.6f) lip.Add(At(strip, z, side) + Vector3.up * 0.03f);
                if (lip.Count > 1) s.VisualOf(Surface.Rail).Bar(lip, 0.06f);
            }
            for (float z = z0 + strip.SectionEase; z < z1 - strip.SectionEase; z += 6.5f)
            {
                var hoop = new List<Vector3>();
                float radius = strip.Half.At(z) * 0.85f + shell + 0.15f;
                for (int i = 0; i <= 10; i++)
                {
                    float a = i / 10f * Mathf.PI * 2f;
                    hoop.Add(new Vector3(strip.Centre.At(z) + Mathf.Sin(a) * radius, strip.ProfileAt(z) + strip.Half.At(z) * 0.85f - Mathf.Cos(a) * radius, z));
                }
                s.VisualOf(Surface.Accent).Bar(hoop, 0.16f);
            }
        }

        // ---- steps ----

        static void ShapeFlight(ModuleShape s, RouteModule m, Flight flight)
        {
            float half = m.FlightHalf, top = m.HeightAt(flight.Start - 1f), foot = top - flight.Count * LayoutPlanner.StepRise;
            float start = flight.Start, end = flight.End;
            s.Both(Surface.Ground, b => b.Quad(new Vector3(-half, top, start - 1f), new Vector3(-half, top, start), new Vector3(half, top, start), new Vector3(half, top, start - 1f), Vector3.up));
            s.Both(Surface.Ground, b => b.Quad(new Vector3(-half, foot, end), new Vector3(-half, foot, end + 1f), new Vector3(half, foot, end + 1f), new Vector3(half, foot, end), Vector3.up));
            for (int i = 0; i < flight.Count; i++)
            {
                float z0 = start + i * LayoutPlanner.StepRun, y = top - (i + 1) * LayoutPlanner.StepRise;
                s.Both(Surface.Edge, b =>
                {
                    b.Quad(new Vector3(-half, y + LayoutPlanner.StepRise, z0), new Vector3(half, y + LayoutPlanner.StepRise, z0), new Vector3(half, y, z0), new Vector3(-half, y, z0), Vector3.forward);
                    b.Quad(new Vector3(-half, y, z0), new Vector3(-half, y, z0 + LayoutPlanner.StepRun), new Vector3(half, y, z0 + LayoutPlanner.StepRun), new Vector3(half, y, z0), Vector3.up);
                });
            }

            // Hubbas cover the join between steps and banks.
            var hubba = Follow(z => m.HeightAt(z), start - 1f, end + 1f, 0.45f);
            foreach (float side in new[] { -1f, 1f })
            {
                s.Solid.Append(Built(b => Beam(b, hubba, side * half - 0.22f, side * half + 0.22f, 1.2f)), p => p);
                // Stone sides with a painted edge to slide on.
                Beam(s.VisualOf(m.Look == Look.Timber ? Surface.Timber : m.Look == Look.Neon ? Surface.Edge : Surface.Masonry), hubba.ConvertAll(p => p - new Vector2(0f, 0.09f)), side * half - 0.2f, side * half + 0.2f, 1.1f);
                Beam(s.VisualOf(Surface.Rail), hubba, side * half - 0.23f, side * half + 0.23f, 0.1f);
                s.Grind(Line(hubba, side * half));
            }
            Rail(s, new[] { new Vector3(0f, top + 0.7f, start - 0.6f), new Vector3(0f, foot + 0.7f, end + 0.6f) },
                z => z < start ? top : z > end ? foot : top - (Mathf.Floor((z - start) / LayoutPlanner.StepRun) + 1f) * LayoutPlanner.StepRise, 0.05f);
        }

        // ---- small parts ----

        static MeshBuilder Built(Action<MeshBuilder> draw) { var b = new MeshBuilder(); draw(b); return b; }

        static List<Vector2> Follow(Func<float, float> height, float z0, float z1, float above, float step = 0.8f)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / step));
            var points = new List<Vector2>(n + 1);
            for (int i = 0; i <= n; i++)
            {
                float z = Mathf.Lerp(z0, z1, i / (float)n);
                points.Add(new Vector2(z, height(z) + above));
            }
            return points;
        }

        static List<Vector3> Line(List<Vector2> profile, float x) => profile.ConvertAll(p => new Vector3(x, p.y, p.x));

        /// <summary>Solid strip whose top follows the profile between two x positions (either order).</summary>
        static void Beam(MeshBuilder mesh, List<Vector2> profile, float xa, float xb, float depth)
        {
            float x0 = Mathf.Min(xa, xb), x1 = Mathf.Max(xa, xb);
            Vector3 P(int i, float x, float drop) => new Vector3(x, profile[i].y - drop, profile[i].x);
            for (int i = 1; i < profile.Count; i++)
            {
                mesh.Quad(P(i - 1, x0, 0f), P(i, x0, 0f), P(i, x1, 0f), P(i - 1, x1, 0f), Vector3.up);
                mesh.Quad(P(i - 1, x0, 0f), P(i, x0, 0f), P(i, x0, depth), P(i - 1, x0, depth), Vector3.left);
                mesh.Quad(P(i - 1, x1, 0f), P(i, x1, 0f), P(i, x1, depth), P(i - 1, x1, depth), Vector3.right);
            }
            int last = profile.Count - 1;
            mesh.Quad(P(0, x0, 0f), P(0, x1, 0f), P(0, x1, depth), P(0, x0, depth), Vector3.back);
            mesh.Quad(P(last, x0, 0f), P(last, x1, 0f), P(last, x1, depth), P(last, x0, depth), Vector3.forward);
        }

        /// <summary>
        /// Bright bar with bold ends and posts, plus the grind line. No collider: the board snaps to the line, and a
        /// thin bar would only trip it. A NaN base height means there is nothing to stand a post on.
        /// </summary>
        static void Rail(ModuleShape s, IReadOnlyList<Vector3> points, Func<float, float> baseHeight, float half = 0.06f)
        {
            var bar = s.VisualOf(Surface.Rail);
            bar.Bar(points, half);
            Vector3 first = points[0], last = points[points.Count - 1];
            // Turned knobs on the ends, and a brighter core line under the rail.
            foreach (var end in new[] { first, last })
                s.VisualOf(Surface.Accent).Prism(end - Vector3.up * half * 2f, half * 4f, half * 2f, half * 2f, 6);
            int posts = Mathf.Max(1, Mathf.RoundToInt((last.z - first.z) / 2.6f)), at = 1;
            for (int n = 0; n <= posts; n++)
            {
                float z = Mathf.Lerp(first.z, last.z, n / (float)posts);
                while (at < points.Count - 1 && points[at].z < z) at++;
                Vector3 p = Vector3.Lerp(points[at - 1], points[at], Mathf.InverseLerp(points[at - 1].z, points[at].z, z));
                float ground = baseHeight(z);
                if (float.IsNaN(ground) || p.y - ground < 0.05f) continue;
                bar.Box(new Vector3(p.x - 0.045f, ground - 0.05f, z - 0.045f), new Vector3(p.x + 0.045f, p.y, z + 0.045f));
                // Foot plate and collar.
                s.VisualOf(Surface.Edge).Box(new Vector3(p.x - 0.15f, ground - 0.05f, z - 0.15f), new Vector3(p.x + 0.15f, ground + 0.05f, z + 0.15f));
                if (p.y - ground > 0.25f) s.VisualOf(Surface.Accent).Box(new Vector3(p.x - 0.08f, p.y - half - 0.12f, z - 0.08f), new Vector3(p.x + 0.08f, p.y - half, z + 0.08f));
            }
            s.Grind(points);
        }
    }
}
