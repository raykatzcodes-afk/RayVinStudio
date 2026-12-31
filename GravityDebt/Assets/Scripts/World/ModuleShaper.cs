using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>The geometry of one module in its own local space, sorted by surface, plus its grind lines.</summary>
    public sealed class ModuleShape
    {
        public readonly Dictionary<Surface, MeshBuilder> Solid = new Dictionary<Surface, MeshBuilder>();
        /// <summary>Drawn but not collided with: thin rails, posts, scenery.</summary>
        public readonly Dictionary<Surface, MeshBuilder> Visual = new Dictionary<Surface, MeshBuilder>();
        public readonly List<Vector3[]> GrindLines = new List<Vector3[]>();

        public MeshBuilder SolidOf(Surface s) => Of(Solid, s);
        public MeshBuilder VisualOf(Surface s) => Of(Visual, s);

        static MeshBuilder Of(Dictionary<Surface, MeshBuilder> set, Surface s)
        {
            if (!set.TryGetValue(s, out var builder)) set[s] = builder = new MeshBuilder();
            return builder;
        }
    }

    /// <summary>Turns a planned module into triangles. Seams are always lane-wide, level and at the planned height.</summary>
    public static class ModuleShaper
    {
        const float Lane = LayoutPlanner.LaneHalf, Half = LayoutPlanner.PlazaHalf;
        const float Slab = 1.2f, PlazaSlab = 2.4f, CurbHeight = 0.35f, CurbWidth = 0.5f, Platform = 1.2f, EdgeTaper = 4f;

        // Cross-sections are (distance outward, height). Arcs start level so the lane runs into them smoothly.
        static readonly Vector2[] QuarterArc = Arc(0f, 2.8f, 78f, 14);
        static readonly Vector2[] BankArc = Arc(0f, 5f, 35f, 8);
        static readonly Vector2[] PipeArc = PipeSection();

        static Vector2[] Arc(float start, float radius, float degrees, int segments)
        {
            var points = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float a = degrees * Mathf.Deg2Rad * i / segments;
                points[i] = new Vector2(start + radius * Mathf.Sin(a), radius * (1f - Mathf.Cos(a)));
            }
            return points;
        }

        static Vector2[] PipeSection()
        {
            const float flat = 2.8f, degrees = 80f;
            float radius = (Lane - flat) / Mathf.Sin(degrees * Mathf.Deg2Rad);
            var points = new List<Vector2> { Vector2.zero };
            points.AddRange(Arc(flat, radius, degrees, 16));
            points[points.Count - 1] = new Vector2(Lane, points[points.Count - 1].y);
            return points.ToArray();
        }

        public static ModuleShape Shape(DistrictPlan plan, RouteModule m)
        {
            var shape = new ModuleShape();
            if (m.IsPlaza)
            {
                var previous = m.Index > 0 ? plan.Modules[m.Index - 1] : null;
                var next = m.Index + 1 < plan.Modules.Count ? plan.Modules[m.Index + 1] : null;
                ShapePlaza(shape, m, previous, next);
            }
            else
            {
                ShapeLane(shape, m);
                ShapeSide(shape, m, m.Left, -1f);
                ShapeSide(shape, m, m.Right, 1f);
            }
            foreach (var feature in m.Features) ShapeFeature(shape, m, feature);
            return shape;
        }

        // ---- main lane ----

        static void ShapeLane(ModuleShape s, RouteModule m)
        {
            if (m.Kind == ModuleKind.HalfPipe) { ShapeHalfPipe(s, m); return; }
            if (m.Kind == ModuleKind.StairSet) { ShapeStairs(s, m); return; }

            bool roof = m.Kind == ModuleKind.Rooftops;
            foreach (var deck in m.Decks)
            {
                Deck(s.SolidOf(roof ? Surface.Edge : Surface.Ground), deck, -Lane, Lane, Slab);
                float z0 = deck[0].x, z1 = deck[deck.Length - 1].x, low = Mathf.Min(deck[0].y, deck[deck.Length - 1].y);
                var under = new Vector3(0f, low - Slab, (z0 + z1) * 0.5f);
                // Inset a little so building walls never share a plane with the slab edge.
                if (roof) s.VisualOf(Surface.Masonry).Taper(under, Lane - 0.3f, (z1 - z0) * 0.5f - 0.3f, 24f, 1f);
                else if (m.Kind == ModuleKind.Islands || m.Kind == ModuleKind.BrokenGround)
                    s.VisualOf(Surface.Masonry).Taper(under, Lane - 0.4f, (z1 - z0) * 0.5f - 0.3f, 5f, 0.45f);
            }

            if (m.Kind == ModuleKind.Water)
                s.SolidOf(Surface.Water).Quad(
                    new Vector3(-Lane, m.WaterLevel, 3f), new Vector3(-Lane, m.WaterLevel, m.Length - 3f),
                    new Vector3(Lane, m.WaterLevel, m.Length - 3f), new Vector3(Lane, m.WaterLevel, 3f), Vector3.up);
        }

        static void ShapeHalfPipe(ModuleShape s, RouteModule m)
        {
            var profile = Densify(m.Decks[0], 0.8f);
            float top = PipeArc[PipeArc.Length - 1].y;
            var lip = new[] { new Vector2(Lane, top), new Vector2(Lane + 2f, top) };
            Func<float, float> rise = z => Fade(z / 7f) * Fade((m.Length - z) / 7f);
            foreach (float side in new[] { -1f, 1f })
            {
                Sweep(s.SolidOf(Surface.Ramp), profile, PipeArc, side, 0f, rise, Slab, false);
                Sweep(s.SolidOf(Surface.Edge), profile, lip, side, 0f, rise, Slab, true);
                Coping(s, profile, side * Lane, top, rise);
            }
        }

        static void ShapeStairs(ModuleShape s, RouteModule m)
        {
            const float inner = 3f;
            float start = m.StairStart, run = m.StairCount * LayoutPlanner.StepRun, end = start + run;
            float foot = -m.StairCount * LayoutPlanner.StepRise;
            var ground = s.SolidOf(Surface.Ground);

            // Smooth banks either side for riders who would rather not jump.
            Deck(ground, m.Decks[0], -Lane, -inner, Slab);
            Deck(ground, m.Decks[0], inner, Lane, Slab);
            Deck(ground, new[] { Vector2.zero, new Vector2(start, 0f) }, -inner, inner, Slab);
            Deck(ground, new[] { new Vector2(end, foot), new Vector2(m.Length, foot) }, -inner, inner, Slab);

            var steps = s.SolidOf(Surface.Edge);
            for (int i = 0; i < m.StairCount; i++)
                steps.Box(new Vector3(-inner, foot - Slab, start + i * LayoutPlanner.StepRun),
                    new Vector3(inner, -(i + 1) * LayoutPlanner.StepRise, start + (i + 1) * LayoutPlanner.StepRun));

            // Hubbas cover the join between steps and banks.
            var hubba = Follow(m, start - 1f, end + 1f, 0.45f);
            foreach (float side in new[] { -1f, 1f })
            {
                Deck(s.SolidOf(Surface.Accent), hubba, side * inner - 0.2f, side * inner + 0.2f, 1f);
                s.GrindLines.Add(Line(hubba, side * inner));
            }
            var handrail = new[] { new Vector3(0f, 0.7f, start - 0.6f), new Vector3(0f, foot + 0.7f, end + 0.6f) };
            Rail(s, handrail, z => z < start ? 0f : z > end ? foot : -(Mathf.Floor((z - start) / LayoutPlanner.StepRun) + 1f) * LayoutPlanner.StepRise);
        }

        // ---- sides ----

        static void ShapeSide(ModuleShape s, RouteModule m, EdgeKind kind, float side)
        {
            switch (kind)
            {
                case EdgeKind.Curb:
                    foreach (var deck in m.Decks) CurbAlong(s, deck, side);
                    break;
                case EdgeKind.Bank:
                case EdgeKind.Quarter:
                    // Edges sink to lane level at each end, so no wall faces a rider arriving from next door.
                    foreach (var deck in m.Decks)
                        Ramp(s, Densify(deck, 0.8f), kind, side, Lane,
                            z => Fade(z / EdgeTaper) * Fade((m.Length - z) / EdgeTaper));
                    break;
                case EdgeKind.Terrace:
                    ShapeTerrace(s, m, side);
                    break;
            }
        }

        static void CurbAlong(ModuleShape s, Vector2[] deck, float side)
        {
            var top = Lifted(deck, CurbHeight);
            Deck(s.SolidOf(Surface.Edge), top, side * Lane, side * (Lane + CurbWidth), Slab + CurbHeight);
            s.GrindLines.Add(Line(top, side * (Lane + 0.1f)));
        }

        static void Ramp(ModuleShape s, Vector2[] profile, EdgeKind kind, float side, float at, Func<float, float> rise)
        {
            var arc = kind == EdgeKind.Bank ? BankArc : QuarterArc;
            Vector2 lip = arc[arc.Length - 1];
            var platform = new[] { lip, new Vector2(lip.x + Platform, lip.y) };
            Sweep(s.SolidOf(Surface.Ramp), profile, arc, side, at, rise, Slab, false);
            Sweep(s.SolidOf(Surface.Edge), profile, platform, side, at, rise, Slab, true);
            Coping(s, profile, side * (at + lip.x), lip.y, rise);
        }

        /// <summary>Grind line and visible pipe along the full-height part of a ramp's lip.</summary>
        static void Coping(ModuleShape s, Vector2[] profile, float x, float height, Func<float, float> rise)
        {
            var line = new List<Vector3>();
            foreach (var p in profile)
                if (rise(p.x) > 0.98f) line.Add(new Vector3(x, p.y + height * rise(p.x) + 0.03f, p.x));
            if (line.Count < 2) return;
            s.VisualOf(Surface.Rail).Bar(line, 0.05f);
            s.GrindLines.Add(line.ToArray());
        }

        static void ShapeTerrace(ModuleShape s, RouteModule m, float side)
        {
            const float inner = LayoutPlanner.TerraceInner, outer = LayoutPlanner.TerraceOuter;
            foreach (var deck in m.Decks)
            {
                var dense = Densify(deck, 0.8f);
                var top = new Vector2[dense.Length];
                var edge = new List<Vector3>();
                for (int i = 0; i < dense.Length; i++)
                {
                    float raise = m.TerraceRaise(dense[i].x);
                    top[i] = new Vector2(dense[i].x, dense[i].y + raise);
                    if (raise > 0.3f) edge.Add(new Vector3(side * (inner + 0.1f), top[i].y, top[i].x));
                }
                Deck(s.SolidOf(Surface.Edge), top, side * inner, side * outer, Slab + LayoutPlanner.TerraceHeight);
                if (edge.Count > 1) s.GrindLines.Add(edge.ToArray());
            }

            // Rails carry the side line over anything worth calling a gap.
            foreach (var gap in m.Gaps)
            {
                if (gap.Length < 2f) continue;
                float a = gap.Start - 2f, b = gap.End + 2f, x = side * (inner + outer) * 0.5f;
                float ya = m.HeightAt(gap.Start) + m.TerraceRaise(gap.Start), yb = m.HeightAt(gap.End) + m.TerraceRaise(gap.End);
                Rail(s, new[]
                {
                    new Vector3(x, ya + 0.45f, a), new Vector3(x, ya + 0.45f, gap.Start),
                    new Vector3(x, yb + 0.45f, gap.End), new Vector3(x, yb + 0.45f, b)
                }, z => z > gap.Start + 0.1f && z < gap.End - 0.1f ? float.NaN : m.HeightAt(z) + m.TerraceRaise(z));
            }
        }

        // ---- plazas ----

        static void ShapePlaza(ModuleShape s, RouteModule m, RouteModule previous, RouteModule next)
        {
            var ground = s.SolidOf(Surface.Ground);
            if (m.Bowl) ShapeBowl(s);
            else ground.Quad(new Vector3(-Half, 0f, 0f), new Vector3(-Half, 0f, Half * 2f),
                new Vector3(Half, 0f, Half * 2f), new Vector3(Half, 0f, 0f), Vector3.up);

            // Slab sides and underside.
            Vector3 a = new Vector3(-Half, 0f, 0f), b = new Vector3(-Half, 0f, Half * 2f), c = new Vector3(Half, 0f, Half * 2f), d = new Vector3(Half, 0f, 0f);
            Vector3 down = Vector3.down * PlazaSlab;
            ground.Quad(a, b, b + down, a + down, Vector3.left);
            ground.Quad(c, d, d + down, c + down, Vector3.right);
            ground.Quad(b, c, c + down, b + down, Vector3.forward);
            ground.Quad(d, a, a + down, d + down, Vector3.back);
            ground.Quad(a + down, b + down, c + down, d + down, Vector3.down);
            s.VisualOf(Surface.Masonry).Taper(new Vector3(0f, -PlazaSlab, Half), Half - 0.5f, Half - 0.5f, 9f, 0.35f);

            // Four sides, each seen as "the right-hand side" of a frame at the plaza centre.
            // Quarter turns from entry direction: 0 right, 1 back, 2 left, 3 front.
            for (int q = 0; q < 4; q++)
            {
                var frame = Matrix4x4.TRS(new Vector3(0f, 0f, Half), Quaternion.Euler(0f, q * 90f, 0f), Vector3.one)
                            * Matrix4x4.Translate(new Vector3(0f, 0f, -Half));
                var part = new ModuleShape();
                bool entry = q == 1 && previous != null;
                bool exit = next != null && q == (m.Turn == 0 ? 3 : m.Turn > 0 ? 0 : 2);
                if (entry) OpenSide(part, previous, true);
                else if (exit) OpenSide(part, next, false);
                else Ramp(part, Densify(new[] { Vector2.zero, new Vector2(Half * 2f, 0f) }, 1.5f), EdgeKind.Quarter, 1f, Half, z => 1f);
                Merge(s, part, frame);
            }

            // Pillars close the outside corners between two ramps.
            Vector2 lip = QuarterArc[QuarterArc.Length - 1];
            float reach = lip.x + Platform;
            for (int q = 0; q < 4; q++)
            {
                var turn = Quaternion.Euler(0f, q * 90f, 0f);
                Vector3 p = new Vector3(0f, 0f, Half) + turn * new Vector3(Half, 0f, Half);
                Vector3 o = new Vector3(0f, 0f, Half) + turn * new Vector3(Half + reach, 0f, Half + reach);
                // Leave out the pair beside the entry, where the lane's own side line comes in.
                if (previous != null && p.z < 1f) continue;
                if (next != null && Touches(m.Turn, p)) continue;
                s.SolidOf(Surface.Masonry).Box(
                    new Vector3(Mathf.Min(p.x, o.x), -PlazaSlab, Mathf.Min(p.z, o.z)),
                    new Vector3(Mathf.Max(p.x, o.x), lip.y, Mathf.Max(p.z, o.z)));
            }

            if (m.Kind == ModuleKind.Exit) ShapeGate(s);
        }

        static bool Touches(int turn, Vector3 corner) => turn == 0 ? corner.z > Half : corner.x * turn > 0f;

        /// <summary>
        /// A lane-wide mouth in the right-hand side. Short curbs fill what is left, except where the neighbour's
        /// side line or ramp skirt runs out level with the plaza.
        /// </summary>
        static void OpenSide(ModuleShape s, RouteModule neighbour, bool isEntry)
        {
            // In this frame z falls away to the rider's right on the way out and to the rider's left on the way in.
            EdgeKind low = isEntry ? neighbour.Left : neighbour.Right, high = isEntry ? neighbour.Right : neighbour.Left;
            if (NeedsCurb(low)) MouthCurb(s, 0f, Half - Lane);
            if (NeedsCurb(high)) MouthCurb(s, Half + Lane, Half * 2f);
        }

        static bool NeedsCurb(EdgeKind kind) => kind == EdgeKind.Curb || kind == EdgeKind.Open;

        static void MouthCurb(ModuleShape s, float z0, float z1)
        {
            s.SolidOf(Surface.Edge).Box(new Vector3(Half - CurbWidth, -0.1f, z0), new Vector3(Half, CurbHeight, z1));
            float x = Half - CurbWidth + 0.1f;
            s.GrindLines.Add(new[] { new Vector3(x, CurbHeight, z0), new Vector3(x, CurbHeight, z1) });
        }

        static void ShapeBowl(ModuleShape s)
        {
            const float radius = 7.5f, depth = 1.3f, wall = 3.4f;
            const int perSide = 16, arcSteps = 10;
            float angle = Mathf.Acos(1f - depth / wall), floor = radius - wall * Mathf.Sin(angle);
            var centre = new Vector3(0f, 0f, Half);

            // Spokes aim at evenly spaced points round the square, corners included, so the apron fills it exactly.
            var rim = new List<Vector3>();
            Vector3[] corners = { new Vector3(-Half, 0f, -Half), new Vector3(-Half, 0f, Half), new Vector3(Half, 0f, Half), new Vector3(Half, 0f, -Half) };
            for (int side = 0; side < 4; side++)
                for (int i = 0; i < perSide; i++)
                    rim.Add(Vector3.Lerp(corners[side], corners[(side + 1) % 4], i / (float)perSide));
            rim.Add(rim[0]);

            // Rings from the middle outwards: (radius, height).
            var rings = new List<Vector2> { new Vector2(0f, -depth), new Vector2(floor * 0.5f, -depth) };
            for (int i = 0; i <= arcSteps; i++)
            {
                float a = angle * i / arcSteps;
                rings.Add(new Vector2(floor + wall * Mathf.Sin(a), i == arcSteps ? 0f : -depth + wall * (1f - Mathf.Cos(a))));
            }

            Vector3 OnRing(Vector2 ring, int spoke) => centre + rim[spoke].normalized * ring.x + Vector3.up * ring.y;
            Vector2 last = rings[rings.Count - 1];
            s.SolidOf(Surface.Ramp).Grid(rings.Count, rim.Count, (r, c) => OnRing(rings[r], c), Vector3.up);
            s.SolidOf(Surface.Ground).Grid(2, rim.Count, (r, c) => r == 0 ? OnRing(last, c) : centre + rim[c], Vector3.up);

            var coping = new Vector3[rim.Count];
            for (int i = 0; i < coping.Length; i++) coping[i] = OnRing(last, i) + Vector3.up * 0.02f;
            s.VisualOf(Surface.Rail).Bar(coping, 0.04f);
            s.GrindLines.Add(coping);
        }

        static void ShapeGate(ModuleShape s)
        {
            var gate = s.VisualOf(Surface.Gate);
            foreach (float side in new[] { -1f, 1f })
                gate.Box(new Vector3(side * 4f - 0.35f, 0f, Half + 1.65f), new Vector3(side * 4f + 0.35f, 5f, Half + 2.35f));
            gate.Box(new Vector3(-5f, 5f, Half + 1.5f), new Vector3(5f, 5.7f, Half + 2.5f));
        }

        // ---- features ----

        static void ShapeFeature(ModuleShape s, RouteModule m, Feature f)
        {
            float x0 = f.X - f.Width * 0.5f, x1 = f.X + f.Width * 0.5f, end = f.Z + f.Length;
            switch (f.Kind)
            {
                case FeatureKind.Rail:
                    Rail(s, Line(Follow(m, f.Z, end, f.Height), f.X), m.HeightAt);
                    break;
                case FeatureKind.Ledge:
                case FeatureKind.ManualPad:
                {
                    var top = Follow(m, f.Z, end, f.Height);
                    Deck(s.SolidOf(Surface.Edge), top, x0, x1, f.Height + 0.1f);
                    s.GrindLines.Add(Line(top, x0 + 0.05f));
                    s.GrindLines.Add(Line(top, x1 - 0.05f));
                    break;
                }
                case FeatureKind.Kicker:
                    Deck(s.SolidOf(Surface.Accent), Raised(m, f, k => k * k), x0, x1, f.Height + 0.1f);
                    break;
                case FeatureKind.Funbox:
                {
                    var top = Raised(m, f, k => Mathf.SmoothStep(0f, 1f, k * 3f) * Mathf.SmoothStep(0f, 1f, (1f - k) * 3f));
                    Deck(s.SolidOf(Surface.Ramp), top, x0, x1, f.Height + 0.1f);
                    var flat = new List<Vector2>();
                    foreach (var p in top) if (p.y - m.HeightAt(p.x) > f.Height * 0.95f) flat.Add(p);
                    if (flat.Count > 1)
                    {
                        s.GrindLines.Add(Line(flat.ToArray(), x0 + 0.05f));
                        s.GrindLines.Add(Line(flat.ToArray(), x1 - 0.05f));
                    }
                    break;
                }
            }
        }

        static Vector2[] Raised(RouteModule m, Feature f, Func<float, float> curve)
        {
            int n = Mathf.Max(10, Mathf.CeilToInt(f.Length / 0.35f));
            var points = new Vector2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n, z = f.Z + f.Length * k;
                points[i] = new Vector2(z, m.HeightAt(z) + f.Height * curve(k));
            }
            return points;
        }

        /// <summary>
        /// Visible bar and posts, plus the grind line. No collider: the board snaps to the line, and a thin bar would
        /// only trip it. A NaN base height means there is nothing to stand a post on.
        /// </summary>
        static void Rail(ModuleShape s, Vector3[] points, Func<float, float> baseHeight)
        {
            var bar = s.VisualOf(Surface.Rail);
            bar.Bar(points, 0.045f);
            for (int i = 1; i < points.Length; i++)
            {
                Vector3 a = points[i - 1], b = points[i];
                int posts = Mathf.Max(1, Mathf.RoundToInt((b.z - a.z) / 2.5f));
                for (int n = 0; n <= posts; n++)
                {
                    if (n == posts && i < points.Length - 1) continue;
                    if (points.Length > 4 && i % 3 != 1 && !(i == points.Length - 1 && n == posts)) continue;
                    Vector3 p = Vector3.Lerp(a, b, n / (float)posts);
                    float ground = baseHeight(p.z);
                    if (float.IsNaN(ground) || p.y - ground < 0.05f) continue;
                    bar.Box(new Vector3(p.x - 0.035f, ground, p.z - 0.035f), new Vector3(p.x + 0.035f, p.y, p.z + 0.035f));
                }
            }
            s.GrindLines.Add(points);
        }

        // ---- building blocks ----

        static float Fade(float k) => Mathf.SmoothStep(0f, 1f, k);

        static Vector2[] Densify(Vector2[] profile, float step)
        {
            var points = new List<Vector2> { profile[0] };
            for (int i = 1; i < profile.Length; i++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt((profile[i].x - profile[i - 1].x) / step));
                for (int k = 1; k <= n; k++)
                    points.Add(k == n ? profile[i] : Vector2.Lerp(profile[i - 1], profile[i], k / (float)n));
            }
            return points.ToArray();
        }

        static Vector2[] Lifted(Vector2[] profile, float by)
        {
            var points = new Vector2[profile.Length];
            for (int i = 0; i < points.Length; i++) points[i] = profile[i] + new Vector2(0f, by);
            return points;
        }

        static Vector2[] Follow(RouteModule m, float z0, float z1, float above)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / 0.5f));
            var points = new Vector2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float z = Mathf.Lerp(z0, z1, i / (float)n);
                points[i] = new Vector2(z, m.HeightAt(z) + above);
            }
            return points;
        }

        static Vector3[] Line(Vector2[] profile, float x)
        {
            var points = new Vector3[profile.Length];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector3(x, profile[i].y, profile[i].x);
            return points;
        }

        /// <summary>Solid strip whose top follows the profile between two x positions (either order).</summary>
        static void Deck(MeshBuilder mesh, Vector2[] profile, float xa, float xb, float depth)
        {
            float x0 = Mathf.Min(xa, xb), x1 = Mathf.Max(xa, xb);
            Vector3 P(int i, float x, float drop) => new Vector3(x, profile[i].y - drop, profile[i].x);
            mesh.Grid(profile.Length, 2, (r, c) => P(r, c == 0 ? x0 : x1, 0f), Vector3.up);
            for (int i = 1; i < profile.Length; i++)
            {
                mesh.Quad(P(i - 1, x0, 0f), P(i, x0, 0f), P(i, x0, depth), P(i - 1, x0, depth), Vector3.left);
                mesh.Quad(P(i - 1, x1, 0f), P(i, x1, 0f), P(i, x1, depth), P(i - 1, x1, depth), Vector3.right);
                mesh.Quad(P(i - 1, x0, depth), P(i, x0, depth), P(i, x1, depth), P(i - 1, x1, depth), Vector3.down);
            }
            int last = profile.Length - 1;
            mesh.Quad(P(0, x0, 0f), P(0, x1, 0f), P(0, x1, depth), P(0, x0, depth), Vector3.back);
            mesh.Quad(P(last, x0, 0f), P(last, x1, 0f), P(last, x1, depth), P(last, x0, depth), Vector3.forward);
        }

        /// <summary>
        /// Drags a cross-section along the profile, outward from x = at on the given side (1 right, -1 left).
        /// Rise scales its height along the way.
        /// </summary>
        static void Sweep(MeshBuilder mesh, Vector2[] profile, Vector2[] section, float side, float at,
            Func<float, float> rise, float depth, bool outerWall)
        {
            Vector3 Top(int r, int c) => new Vector3(side * (at + section[c].x), profile[r].y + section[c].y * rise(profile[r].x), profile[r].x);
            Vector3 Under(int r, int c) => new Vector3(side * (at + section[c].x), profile[r].y - depth, profile[r].x);
            int lastRow = profile.Length - 1, lastColumn = section.Length - 1;

            mesh.Grid(profile.Length, section.Length, Top, Vector3.up);
            for (int r = 1; r <= lastRow; r++)
            {
                mesh.Quad(Under(r - 1, 0), Under(r, 0), Under(r, lastColumn), Under(r - 1, lastColumn), Vector3.down);
                if (outerWall)
                    mesh.Quad(Top(r - 1, lastColumn), Top(r, lastColumn), Under(r, lastColumn), Under(r - 1, lastColumn), Vector3.right * side);
            }
            for (int c = 1; c <= lastColumn; c++)
            {
                mesh.Quad(Top(0, c - 1), Top(0, c), Under(0, c), Under(0, c - 1), Vector3.back);
                mesh.Quad(Top(lastRow, c - 1), Top(lastRow, c), Under(lastRow, c), Under(lastRow, c - 1), Vector3.forward);
            }
        }

        static void Merge(ModuleShape into, ModuleShape part, Matrix4x4 frame)
        {
            foreach (var pair in part.Solid) into.SolidOf(pair.Key).Append(pair.Value, frame);
            foreach (var pair in part.Visual) into.VisualOf(pair.Key).Append(pair.Value, frame);
            foreach (var line in part.GrindLines)
            {
                var moved = new Vector3[line.Length];
                for (int i = 0; i < line.Length; i++) moved[i] = frame.MultiplyPoint3x4(line[i]);
                into.GrindLines.Add(moved);
            }
        }
    }
}
