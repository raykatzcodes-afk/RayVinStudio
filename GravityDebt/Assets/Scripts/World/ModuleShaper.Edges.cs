using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    public static partial class ModuleShaper
    {
        const float EdgeFade = 5f, Platform = 1.2f;

        // Cross-sections are (distance outward, height). Arcs start level so the lane runs into them smoothly.
        static readonly Vector2[] QuarterFine = Arc(2.6f, 78f, 12), QuarterCoarse = Arc(2.6f, 78f, 6);
        static readonly Vector2[] BankFine = Arc(5f, 35f, 7), BankCoarse = Arc(5f, 35f, 4);
        static readonly Vector2[] WallFine = Arc(3.4f, 80f, 12), WallCoarse = Arc(3.4f, 80f, 6);

        static Vector2[] Arc(float radius, float degrees, int segments)
        {
            var points = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float a = degrees * Mathf.Deg2Rad * i / segments;
                points[i] = new Vector2(radius * Mathf.Sin(a), radius * (1f - Mathf.Cos(a)));
            }
            return points;
        }

        static void ShapeEdge(ModuleShape s, RouteModule m, Strip strip, int stripIndex, EdgeKind kind, float side)
        {
            if (kind == EdgeKind.Open) return;
            bool before = side < 0f ? m.LeftJoinsBefore : m.RightJoinsBefore, after = side < 0f ? m.LeftJoinsAfter : m.RightJoinsAfter;
            for (int d = 0; d < strip.Decks.Count; d++)
            {
                var deck = strip.Decks[d];
                float z0 = deck[0].x, z1 = deck[deck.Length - 1].x;
                bool fadeIn = d > 0 || stripIndex > 0 || !before, fadeOut = d < strip.Decks.Count - 1 || stripIndex > 0 || !after;
                // Ramps sink to lane level at open ends, so no wall faces a rider arriving from next door.
                float Fade(float z) => (fadeIn ? Mathf.SmoothStep(0f, 1f, (z - z0) / EdgeFade) : 1f) * (fadeOut ? Mathf.SmoothStep(0f, 1f, (z1 - z) / EdgeFade) : 1f);
                var run = new EdgeRun
                {
                    Shape = s, Module = m, Side = side,
                    Fine = SolidRows(m, strip, deck, z0, z1), Coarse = FacetRows(m, deck, z0, z1),
                    Base = z => At(strip, z, side)
                };
                switch (kind)
                {
                    case EdgeKind.Curb: ShapeCurb(run, 0.35f, 0.5f, z => 1f, Surface.Edge); run.Line(0.1f, z => 0.35f); break;
                    case EdgeKind.Bank: ShapeRamp(run, BankFine, BankCoarse, Fade); break;
                    case EdgeKind.Quarter: ShapeRamp(run, QuarterFine, QuarterCoarse, Fade); break;
                    case EdgeKind.Wall: ShapeCliff(run, Fade); break;
                    case EdgeKind.Parapet: ShapeParapet(run, z0, z1); break;
                    case EdgeKind.Fence: ShapeFence(run, z0, z1); break;
                    case EdgeKind.Lip: ShapeLip(run, strip); break;
                    case EdgeKind.Terrace: ShapeTerrace(run); break;
                }
            }
            if (kind == EdgeKind.Terrace) TerraceRails(s, m, strip, side);
        }

        /// <summary>One side of one unbroken stretch.</summary>
        sealed class EdgeRun
        {
            public ModuleShape Shape;
            public RouteModule Module;
            public float Side;
            public List<float> Fine, Coarse;
            public Func<float, Vector3> Base;

            public Vector3 Out(float z, Vector2 section, float rise) => Base(z) + new Vector3(Side * section.x, section.y * rise, 0f);

            /// <summary>Drags a cross-section along the edge.</summary>
            public void Sweep(MeshBuilder mesh, List<float> rows, Vector2[] section, Func<float, float> rise) =>
                mesh.Sheet(rows.Count, section.Length, (r, c) => Out(rows[r], section[c], rise(rows[r])), Side < 0f);

            /// <summary>Outside wall, underside and ends below a swept section.</summary>
            public void Skirt(MeshBuilder mesh, List<float> rows, Vector2[] section, Func<float, float> rise, float depth, int courses)
            {
                Vector2 last = section[section.Length - 1];
                Vector3 Low(float z, float x) => Base(z) + new Vector3(Side * x, -depth, 0f);
                for (int v = 0; v < courses; v++)
                {
                    float a = v / (float)courses, b = (v + 1f) / courses;
                    mesh.Sheet(rows.Count, 2, (r, c) => Vector3.Lerp(Out(rows[r], last, rise(rows[r])), Low(rows[r], last.x), c == 0 ? a : b), Side < 0f);
                }
                mesh.Sheet(rows.Count, 2, (r, c) => Low(rows[r], c == 0 ? section[0].x : last.x), Side > 0f);
                foreach (float z in new[] { rows[0], rows[rows.Count - 1] })
                    for (int c = 1; c < section.Length; c++)
                        mesh.Quad(Out(z, section[c - 1], rise(z)), Out(z, section[c], rise(z)), Low(z, section[c].x), Low(z, section[c - 1].x), z == rows[0] ? Vector3.back : Vector3.forward);
            }

            public void Line(float x, Func<float, float> height, float from = float.MinValue, float to = float.MaxValue)
            {
                var line = new List<Vector3>();
                float last = float.MinValue;
                foreach (float z in Fine)
                {
                    bool end = z == Fine[Fine.Count - 1];
                    if (z < from || z > to || z - last < 1.5f && !end) continue;
                    line.Add(Out(z, new Vector2(x, height(z)), 1f));
                    last = z;
                }
                if (line.Count > 1) Shape.Grind(line);
            }

            public Surface WallSurface => Module.Look == Look.Timber ? Surface.Timber : Module.Look == Look.Neon ? Surface.Edge : Surface.Masonry;
        }

        static void ShapeCurb(EdgeRun run, float height, float width, Func<float, float> rise, Surface surface)
        {
            var section = new[] { Vector2.zero, new Vector2(0f, height), new Vector2(width, height) };
            run.Sweep(run.Shape.Solid, run.Fine, section, rise);
            run.Skirt(run.Shape.Solid, run.Fine, section, rise, SolidDepth, 1);
            var mesh = run.Shape.VisualOf(surface);
            run.Sweep(mesh, run.Coarse, section, rise);
            run.Skirt(mesh, run.Coarse, section, rise, 0.9f, 1);
        }

        static void ShapeRamp(EdgeRun run, Vector2[] fine, Vector2[] coarse, Func<float, float> rise)
        {
            Vector2 lip = fine[fine.Length - 1];
            var platform = new[] { lip, new Vector2(lip.x + Platform, lip.y) };
            run.Sweep(run.Shape.Solid, run.Fine, fine, rise);
            run.Sweep(run.Shape.Solid, run.Fine, platform, rise);
            run.Skirt(run.Shape.Solid, run.Fine, new[] { fine[0], lip, platform[1] }, rise, SolidDepth, 1);
            run.Sweep(run.Shape.VisualOf(run.Module.Look == Look.Earth ? Surface.Ground : Surface.Ramp), run.Coarse, coarse, rise);
            run.Sweep(run.Shape.VisualOf(Surface.Edge), run.Coarse, platform, rise);
            run.Skirt(run.Shape.VisualOf(run.WallSurface), run.Coarse, new[] { fine[0], lip, platform[1] }, rise, 1.4f, 3);
            Coping(run, lip, rise);
        }

        /// <summary>Grind line and a visible pipe along the full-height part of a lip.</summary>
        static void Coping(EdgeRun run, Vector2 lip, Func<float, float> rise)
        {
            float from = float.MaxValue, to = float.MinValue;
            foreach (float z in run.Fine) if (rise(z) > 0.97f) { from = Mathf.Min(from, z); to = Mathf.Max(to, z); }
            if (to - from < 1.5f) return;
            var line = new List<Vector3>();
            int n = Mathf.CeilToInt((to - from) / 1.6f);
            for (int i = 0; i <= n; i++)
            {
                float z = Mathf.Lerp(from, to, i / (float)n);
                line.Add(run.Out(z, lip, rise(z)) + Vector3.up * 0.03f);
            }
            run.Shape.VisualOf(Surface.Rail).Bar(line, 0.06f);
            run.Shape.Grind(line);
        }

        /// <summary>A rideable foot and a rough cliff above it.</summary>
        static void ShapeCliff(EdgeRun run, Func<float, float> rise)
        {
            Vector2 lip = WallFine[WallFine.Length - 1];
            var above = new[] { lip, new Vector2(lip.x + 0.5f, 6.5f), new Vector2(lip.x + 2f, 6.8f) };
            run.Sweep(run.Shape.Solid, run.Fine, WallFine, rise);
            run.Sweep(run.Shape.Solid, run.Fine, above, rise);
            run.Skirt(run.Shape.Solid, run.Fine, new[] { Vector2.zero, lip, above[2] }, rise, SolidDepth, 1);
            run.Sweep(run.Shape.VisualOf(Surface.Ramp), run.Coarse, WallCoarse, rise);

            var rock = run.Shape.VisualOf(Surface.Masonry);
            var rows = run.Coarse;
            int seed = run.Module.Index * 2 + (run.Side > 0f ? 1 : 0);
            Vector2 Rough(int r, int c)
            {
                if (c == 0) return lip;
                float a = Jitter(seed, r, c), b = Jitter(seed, r, c + 9);
                switch (c)
                {
                    case 1: return new Vector2(lip.x + 0.55f + 0.3f * a, 4.1f + 0.4f * b);
                    case 2: return new Vector2(lip.x + 0.8f + 0.45f * a, 5.6f + 0.7f * b);
                    case 3: return new Vector2(lip.x + 1.6f + 0.4f * a, 6.9f + 1.1f * b);
                    case 4: return new Vector2(lip.x + 2.5f + 0.2f * a, 5f + b);
                    default: return new Vector2(lip.x + 2.4f, -1.2f);
                }
            }
            rock.Sheet(rows.Count, 6, (r, c) => run.Out(rows[r], Rough(r, c), c == 5 ? 1f : rise(rows[r])), run.Side < 0f);
        }

        static void ShapeParapet(EdgeRun run, float z0, float z1)
        {
            const float height = 0.75f;
            ShapeCurb(run, height, 0.7f, z => 1f, Surface.Masonry);
            run.Line(0.12f, z => height);
            // Merlons stand on the outer half, clear of anyone grinding the inner one.
            var stone = run.Shape.VisualOf(run.Module.Look == Look.Neon ? Surface.Edge : Surface.Masonry);
            for (float z = z0 + 1f; z < z1 - 1.6f; z += 2.5f)
            {
                Vector3 a = run.Out(z, new Vector2(0.36f, height), 1f), b = run.Out(z + 1.2f, new Vector2(0.74f, height), 1f);
                stone.Box(new Vector3(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y) - 0.1f, a.z), new Vector3(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y) + 0.65f + 0.08f * Jitter(run.Module.Index, (int)(z * 4f), 3), b.z));
            }
        }

        static void ShapeFence(EdgeRun run, float z0, float z1)
        {
            const float height = 0.62f, at = 0.16f;
            ShapeCurb(run, 0.14f, 0.32f, z => 1f, Surface.Timber);
            var timber = run.Shape.VisualOf(Surface.Timber);
            var top = new List<Vector3>();
            int n = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / 2f));
            for (int i = 0; i <= n; i++)
            {
                Vector3 p = run.Out(Mathf.Lerp(z0 + 0.1f, z1 - 0.1f, i / (float)n), new Vector2(at, height), 1f);
                top.Add(p);
                timber.Box(p + new Vector3(-0.08f, -height - 0.2f, -0.08f), p + new Vector3(0.08f, -0.03f, 0.08f));
            }
            run.Shape.VisualOf(Surface.Rail).Bar(top, 0.065f);
            timber.Bar(top.ConvertAll(p => p + Vector3.down * 0.3f), 0.05f);
            run.Shape.Grind(top);
        }

        /// <summary>A deck to stand on beside a half pipe.</summary>
        static void ShapeLip(EdgeRun run, Strip strip)
        {
            var section = new[] { Vector2.zero, new Vector2(1.5f, 0f) };
            Func<float, float> rise = z => 1f;
            run.Sweep(run.Shape.Solid, run.Fine, section, rise);
            run.Skirt(run.Shape.Solid, run.Fine, section, rise, SolidDepth, 1);
            run.Sweep(run.Shape.VisualOf(Surface.Edge), run.Coarse, section, rise);
            run.Skirt(run.Shape.VisualOf(run.WallSurface), run.Coarse, section, rise, 1.2f, 1);
            Coping(run, Vector2.zero, strip.Rise);
        }

        static void ShapeTerrace(EdgeRun run)
        {
            var m = run.Module;
            var section = new[] { Vector2.zero, new Vector2(0f, 1f), new Vector2(LayoutPlanner.TerraceWidth, 1f) };
            run.Sweep(run.Shape.Solid, run.Fine, section, m.TerraceRaise);
            run.Skirt(run.Shape.Solid, run.Fine, section, m.TerraceRaise, SolidDepth, 1);
            run.Sweep(run.Shape.VisualOf(Surface.Edge), run.Coarse, section, m.TerraceRaise);
            run.Skirt(run.Shape.VisualOf(run.WallSurface), run.Coarse, section, m.TerraceRaise, 2f, 3);
            float from = m.TerraceStarts ? 4f : float.MinValue, to = m.TerraceEnds ? m.Length - 4f : float.MaxValue;
            run.Line(0.1f, m.TerraceRaise, from, to);
        }

        /// <summary>Rails carry the side line over anything worth calling a gap.</summary>
        static void TerraceRails(ModuleShape s, RouteModule m, Strip strip, float side)
        {
            foreach (var gap in strip.Gaps)
            {
                if (gap.Length < 2f) continue;
                float x = side * (strip.Half.At(gap.Start) + LayoutPlanner.TerraceWidth * 0.5f);
                float ya = m.HeightAt(gap.Start) + m.TerraceRaise(gap.Start), yb = m.HeightAt(gap.End) + m.TerraceRaise(gap.End);
                Rail(s, new[]
                {
                    new Vector3(x, m.HeightAt(gap.Start - 2f) + m.TerraceRaise(gap.Start - 2f) + 0.45f, gap.Start - 2f), new Vector3(x, ya + 0.45f, gap.Start),
                    new Vector3(x, yb + 0.45f, gap.End), new Vector3(x, yb + 0.45f, gap.End + 2f)
                }, z => z > gap.Start + 0.1f && z < gap.End - 0.1f ? float.NaN : m.HeightAt(z) + m.TerraceRaise(z));
            }
        }
    }
}
