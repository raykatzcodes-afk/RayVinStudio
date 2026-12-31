using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    public static partial class ModuleShaper
    {
        static float Smooth(float k) => Mathf.SmoothStep(0f, 1f, k);

        static void ShapeFeature(ModuleShape s, RouteModule m, Feature f)
        {
            float x0 = f.X - f.Width * 0.5f, x1 = f.X + f.Width * 0.5f, step = m.Bends.Count > 0 ? 1f : 2.5f;
            Func<float, float> ground = z => m.GroundNear(f.X, z);
            var block = m.Look == Look.Timber ? Surface.Timber : Surface.Edge;
            switch (f.Kind)
            {
                case FeatureKind.Rail:
                    Rail(s, Line(Follow(ground, f.Z, f.End, f.Height, step), f.X), z => m.SurfaceAt(f.X, z));
                    break;
                case FeatureKind.Ledge:
                case FeatureKind.ManualPad:
                {
                    var top = Follow(ground, f.Z, f.End, f.Height, 1.2f);
                    s.Both(f.Kind == FeatureKind.Ledge && m.Look == Look.Stone ? Surface.Masonry : block, b => Beam(b, top, x0, x1, f.Height + 0.25f));
                    foreach (float x in new[] { x0 + 0.06f, x1 - 0.06f })
                    {
                        var edge = Line(top, x);
                        s.VisualOf(Surface.Rail).Bar(edge.ConvertAll(p => p + Vector3.up * 0.005f), 0.045f);
                        s.Grind(edge);
                    }
                    break;
                }
                case FeatureKind.Log:
                {
                    // A squared-off trunk: eight sides to look at, a plain block to hit.
                    var top = Follow(ground, f.Z, f.End, f.Height, 1.2f);
                    Beam(s.Solid, top, x0 + 0.1f, x1 - 0.1f, f.Height + 0.25f);
                    float radius = f.Width * 0.5f;
                    s.VisualOf(Surface.Timber).Sheet(top.Count, 9, (r, c) =>
                    {
                        float a = (c / 8f * 2f - 1f) * Mathf.PI;
                        return new Vector3(f.X + Mathf.Sin(a) * radius, top[r].y - radius + Mathf.Cos(a) * radius, top[r].x);
                    });
                    foreach (int r in new[] { 0, top.Count - 1 })
                        s.VisualOf(Surface.Edge).Box(new Vector3(f.X - radius * 0.65f, top[r].y - radius * 1.65f, top[r].x - 0.03f), new Vector3(f.X + radius * 0.65f, top[r].y - radius * 0.35f, top[r].x + 0.03f));
                    s.Grind(Line(top, f.X));
                    break;
                }
                case FeatureKind.Kicker:
                {
                    Block(s, m, f, m.Look == Look.Neon ? Surface.Accent : Surface.Ramp, k => k * k);
                    // Bright boards along the lip and stringers down both sides, so a jump reads as one from afar.
                    float Up(float z) { float k = Mathf.InverseLerp(f.Z, f.End, z); return m.GroundNear(f.X, z) + f.Height * k * k; }
                    float back = f.End - Mathf.Min(0.35f, f.Length * 0.12f);
                    s.VisualOf(Surface.Accent).Quad(new Vector3(x0, Up(back) + 0.012f, back), new Vector3(x0, Up(f.End) + 0.012f, f.End), new Vector3(x1, Up(f.End) + 0.012f, f.End), new Vector3(x1, Up(back) + 0.012f, back), Vector3.up);
                    foreach (float x in new[] { x0, x1 })
                    {
                        var side = Follow(Up, f.Z + 0.2f, f.End, -0.07f, 0.8f);
                        s.VisualOf(m.Look == Look.Neon ? Surface.Glow : Surface.Timber).Bar(Line(side, x), 0.085f);
                        for (float z = f.Z + f.Length * 0.45f; z <= f.End; z += f.Length * 0.27f)
                            s.VisualOf(Surface.Timber).Box(new Vector3(x - 0.09f, m.GroundNear(f.X, z) - 0.1f, z - 0.09f), new Vector3(x + 0.09f, Up(z) - 0.02f, z + 0.09f));
                    }
                }
                    break;
                case FeatureKind.Funbox:
                {
                    Func<float, float> curve = k => Smooth(k * 3f) * Smooth((1f - k) * 3f);
                    Block(s, m, f, m.Look == Look.Timber ? Surface.Timber : Surface.Ramp, curve);
                    var flat = Follow(ground, f.Z + f.Length * 0.32f, f.Z + f.Length * 0.68f, f.Height, 1.2f);
                    foreach (float x in new[] { x0 + 0.06f, x1 - 0.06f })
                    {
                        s.VisualOf(Surface.Rail).Bar(Line(flat, x), 0.05f);
                        s.Grind(Line(flat, x));
                    }
                    break;
                }
                case FeatureKind.Pyramid:
                    Patch(s, m, f, Surface.Ramp, (u, v) => Smooth(Mathf.Min(1f, Mathf.Min(1f - Mathf.Abs(u), 1f - Mathf.Abs(v)) * 1.7f)));
                    break;
                case FeatureKind.Mogul:
                    Patch(s, m, f, Surface.Ground, (u, v) => Smooth(1f - Mathf.Sqrt(u * u + v * v)));
                    break;
                case FeatureKind.Hip:
                {
                    // Rises towards the side of the park it stands on.
                    float side = f.X < 0f ? -1f : 1f;
                    Patch(s, m, f, Surface.Ramp, (u, v) => Smooth((1f + u * side) * 0.62f) * Smooth((1f - Mathf.Abs(v)) * 1.5f) * Smooth((1f - u * side) * 3f));
                    break;
                }
                case FeatureKind.Spine:
                {
                    Patch(s, m, f, Surface.Ramp, (u, v) => Mathf.Pow(1f - Mathf.Abs(v), 1.7f) * Smooth((1f - Mathf.Abs(u)) * 5f));
                    float mid = f.Z + f.Length * 0.5f, reach = f.Width * 0.39f;
                    var crest = new List<Vector3>();
                    for (int i = 0; i <= 4; i++)
                    {
                        float x = f.X + (i / 2f - 1f) * reach;
                        crest.Add(new Vector3(x, m.GroundNear(x, mid) + f.Height + 0.02f, mid));
                    }
                    s.VisualOf(Surface.Rail).Bar(crest, 0.07f);
                    s.Grind(crest);
                    break;
                }
                case FeatureKind.Billboard: ShapeBillboard(s, m, f); break;
                case FeatureKind.SlalomGate:
                    foreach (float x in new[] { x0, x1 })
                    {
                        float y = ground(f.Z), lean = x < f.X ? 0.7f : -0.7f;
                        s.VisualOf(Surface.Rail).Prism(new Vector3(x, y - 0.2f, f.Z), f.Height + 0.2f, 0.06f, 0.05f, 5);
                        s.VisualOf(Surface.Accent).Quad(new Vector3(x, y + f.Height, f.Z), new Vector3(x + lean, y + f.Height - 0.2f, f.Z), new Vector3(x + lean, y + f.Height - 0.5f, f.Z), new Vector3(x, y + f.Height - 0.75f, f.Z), Vector3.back);
                        s.VisualOf(Surface.Accent).Quad(new Vector3(x, y + f.Height, f.Z + 0.03f), new Vector3(x + lean, y + f.Height - 0.2f, f.Z + 0.03f), new Vector3(x + lean, y + f.Height - 0.5f, f.Z + 0.03f), new Vector3(x, y + f.Height - 0.75f, f.Z + 0.03f), Vector3.forward);
                    }
                    break;
                case FeatureKind.Pool:
                {
                    // A sheet of shallow water in a dip: something to splash through, not a hazard.
                    float mid = f.Z + f.Length * 0.5f, level = m.HeightAt(mid) - f.Height, radius = f.Width * 0.5f;
                    var centre = new Vector3(f.X, level, mid);
                    Vector3 Rim(int i)
                    {
                        float a = i / 9f * Mathf.PI * 2f, r = radius * (0.62f + 0.05f * Jitter(m.Index, i % 9, (int)f.Z));
                        return centre + new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
                    }
                    for (int i = 0; i < 9; i++) s.VisualOf(Surface.Water).Quad(centre, Rim(i), Rim(i + 1), centre, Vector3.up);
                    break;
                }
            }
        }

        /// <summary>Straight-sided shape whose height follows a curve along its length.</summary>
        static void Block(ModuleShape s, RouteModule m, Feature f, Surface surface, Func<float, float> curve)
        {
            List<Vector2> Top(float step) => Follow(z => m.GroundNear(f.X, z) + f.Height * curve(Mathf.InverseLerp(f.Z, f.End, z)), f.Z, f.End, 0.01f, step);
            float x0 = f.X - f.Width * 0.5f, x1 = f.X + f.Width * 0.5f;
            Beam(s.Solid, Top(0.3f), x0, x1, f.Height + 0.2f);
            Beam(s.VisualOf(surface), Top(0.6f), x0, x1, f.Height + 0.2f);
        }

        /// <summary>A raised patch that meets the ground all round. Shape takes -1..1 across and along.</summary>
        static void Patch(ModuleShape s, RouteModule m, Feature f, Surface surface, Func<float, float, float> shape)
        {
            void Draw(MeshBuilder mesh, float step)
            {
                int rows = Mathf.CeilToInt(f.Length / step / 2f) * 2 + 1, columns = Mathf.CeilToInt(f.Width / step / 2f) * 2 + 1;
                mesh.Sheet(rows, columns, (r, c) =>
                {
                    float u = c * 2f / (columns - 1f) - 1f, v = r * 2f / (rows - 1f) - 1f;
                    float x = f.X + u * f.Width * 0.5f, z = f.Z + (v + 1f) * 0.5f * f.Length;
                    return new Vector3(x, m.GroundNear(x, z) + f.Height * shape(u, v) + 0.005f, z);
                });
            }
            Draw(s.Solid, 0.4f);
            Draw(s.VisualOf(surface), 0.95f);
        }

        /// <summary>A sign that leans back into a bank: ride up it, or grind its top edge.</summary>
        static void ShapeBillboard(ModuleShape s, RouteModule m, Feature f)
        {
            float side = f.X < 0f ? -1f : 1f, inner = f.X - side * f.Width * 0.5f, outer = f.X + side * f.Width * 0.5f;
            float Rise(float z) => Smooth((z - f.Z) / 2.5f) * Smooth((f.End - z) / 2.5f);
            void Draw(MeshBuilder mesh, float step, int columns)
            {
                var rows = Rows(Array.Empty<Vector2>(), f.Z, f.End, step, step);
                Vector3 Face(int r, int c)
                {
                    float k = c / (columns - 1f), x = Mathf.Lerp(inner, outer, k);
                    return new Vector3(x, m.GroundNear(x, rows[r]) + f.Height * k * k * Rise(rows[r]) + 0.005f, rows[r]);
                }
                mesh.Sheet(rows.Count, columns, Face, side < 0f);
                mesh.Sheet(rows.Count, 2, (r, c) => c == 0 ? Face(r, columns - 1) : new Vector3(outer, m.GroundNear(outer, rows[r]) - 0.2f, rows[r]), side < 0f);
            }
            Draw(s.Solid, 0.6f, 8);
            Draw(s.VisualOf(Surface.Ramp), 1.2f, 4);

            var top = Follow(z => m.GroundNear(outer, z) + f.Height, f.Z + 2.6f, f.End - 2.6f, 0.04f, 1.2f);
            s.VisualOf(Surface.Rail).Bar(Line(top, outer), 0.07f);
            s.Grind(Line(top, outer));
            // The sign itself stands behind, with plain bands of light on it.
            float back = outer + side * 0.35f, mid = f.Z + f.Length * 0.5f, foot = m.GroundNear(outer, mid) + f.Height + 0.6f;
            foreach (float z in new[] { f.Z + 2.8f, f.End - 2.8f })
                s.VisualOf(Surface.Masonry).Box(new Vector3(back - 0.12f, foot - f.Height - 0.8f, z - 0.12f), new Vector3(back + 0.12f, foot + 2.6f, z + 0.12f));
            s.VisualOf(Surface.Edge).Box(new Vector3(back - 0.1f, foot, f.Z + 1.8f), new Vector3(back + 0.1f, foot + 2.6f, f.End - 1.8f));
            for (int i = 0; i < 3; i++)
            {
                float z = f.Z + 2.4f + i * 2.2f, y = foot + 0.35f + 0.65f * i;
                s.VisualOf(i == 1 ? Surface.Accent : Surface.Glow).Box(new Vector3(back - 0.16f, y, z), new Vector3(back + 0.16f, y + 0.5f, z + 2f));
            }
        }

        // ---- trimmings that belong to a kind of module ----

        static void Dress(ModuleShape s, RouteModule m)
        {
            switch (m.Kind)
            {
                case ModuleKind.Spawn: Backstop(s, m, 0f, -0.7f); break;
                case ModuleKind.Exit:
                    Backstop(s, m, m.Length, 0.7f);
                    break;
                case ModuleKind.Spiral: SpiralCore(s, m); break;
                case ModuleKind.GlassPipe:
                    for (float z = 11f; z < m.Length - 10f; z += 8f)
                    {
                        var hoop = new List<Vector3>();
                        for (int i = 0; i <= 8; i++)
                        {
                            float a = (i / 4f - 1f) * Mathf.PI * 0.5f, half = m.Main.Half.At(z) + 1.7f;
                            hoop.Add(new Vector3(Mathf.Sin(a) * half, m.HeightAt(z) + 1f + Mathf.Cos(a) * half, z));
                        }
                        s.VisualOf(Surface.Glow).Bar(hoop, 0.13f);
                    }
                    break;
                case ModuleKind.Highway:
                {
                    var upper = m.Strips[1];
                    float side = Mathf.Sign(upper.Centre.At(0f));
                    for (float z = upper.Start + 20f; z < upper.End - 2f; z += 11f)
                    {
                        float y = upper.ProfileAt(z) - 0.75f, x = side * (m.Main.Half.At(z) + 1f);
                        if (y - m.HeightAt(z) < 3f) continue;
                        s.VisualOf(Surface.Masonry).Box(new Vector3(x - 0.35f, m.HeightAt(z) - Hang(m, 8f), z - 0.35f), new Vector3(x + 0.35f, y, z + 0.35f));
                        s.VisualOf(Surface.Masonry).Bar(new[] { new Vector3(x, y, z), new Vector3(upper.Centre.At(z) - side * 2.6f, y, z) }, 0.2f);
                    }
                    break;
                }
                case ModuleKind.TempleSteps:
                case ModuleKind.MarketSquare:
                    for (float z = 8f; z < m.Length - 5f; z += 7f)
                        foreach (float side in new[] { -1f, 1f })
                        {
                            float broken = Jitter(m.Index, (int)z, (int)side), x = side * (m.ReachAt(z) + 0.4f), y = m.HeightAt(z);
                            var foot = new Vector3(x, y - 1f, z);
                            if (m.Kind == ModuleKind.TempleSteps)
                            {
                                s.VisualOf(Surface.Masonry).Box(foot - new Vector3(0.7f, 0.6f, 0.7f), foot + new Vector3(0.7f, 1f, 0.7f));
                                s.VisualOf(Surface.Masonry).Prism(foot + Vector3.up, 3.6f + 2f * broken, 0.5f, 0.42f, 7, 3);
                                if (broken > 0.2f) s.VisualOf(Surface.Edge).Box(foot + new Vector3(-0.65f, 4.6f + 2f * broken, -0.65f), foot + new Vector3(0.65f, 5f + 2f * broken, 0.65f));
                            }
                            else if (broken > -0.3f)
                            {
                                s.VisualOf(Surface.Timber).Prism(foot, 4.2f, 0.12f, 0.09f, 5);
                                s.VisualOf(Surface.Accent).Taper(foot + new Vector3(0f, 4.3f, 0f), 0.1f, 0.1f, 0.9f, 11f);
                            }
                        }
                    break;
            }
        }

        /// <summary>A low wall across the end of the road.</summary>
        static void Backstop(ModuleShape s, RouteModule m, float z, float thick)
        {
            float half = m.Main.Half.At(z) + 0.5f, y = m.HeightAt(z);
            var min = new Vector3(-half, y - 1f, Mathf.Min(z, z + thick));
            var max = new Vector3(half, y + 1.3f, Mathf.Max(z, z + thick));
            s.Solid.Box(min, max);
            var stone = s.VisualOf(Surface.Masonry);
            foreach (float at in new[] { min.z, max.z })
                stone.Blocks(new Vector3(min.x, max.y, at), new Vector3(max.x, max.y, at), new Vector3(max.x, min.y, at), new Vector3(min.x, min.y, at), at == min.z ? Vector3.back : Vector3.forward, 0.6f, 1.4f);
            s.VisualOf(Surface.Edge).Box(new Vector3(min.x - 0.1f, max.y, min.z - 0.1f), new Vector3(max.x + 0.1f, max.y + 0.18f, max.z + 0.1f));
        }

        /// <summary>The trunk, tower or shaft a spiral winds round.</summary>
        static void SpiralCore(ModuleShape s, RouteModule m)
        {
            Vector3 middle = Vector3.zero;
            int n = Mathf.CeilToInt(m.Length / 2f);
            for (int i = 0; i < n; i++) middle += m.Curl(new Vector3(0f, 0f, m.Length * (i + 0.5f) / n)) / n;
            float radius = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float z = m.Length * (i + 0.5f) / n;
                Vector3 d = m.Curl(new Vector3(0f, 0f, z)) - middle;
                radius = Mathf.Min(radius, new Vector2(d.x, d.z).magnitude - m.Main.Half.At(z));
            }
            radius -= 1.2f;
            if (radius < 0.8f) return;
            float low = m.EndHeight - Hang(m, 5f);
            // Straight into module space: this one must not be bent with the road.
            var core = new MeshBuilder { TintSpread = 1f };
            core.Prism(new Vector3(middle.x, low, middle.z), 5f - low, radius, radius * 0.8f, 8, 6);
            var target = s.VisualOf(m.Look == Look.Timber ? Surface.Timber : m.Look == Look.Neon ? Surface.Glass : Surface.Masonry);
            var warp = target.Warp;
            target.Warp = null;
            target.Append(core, p => p);
            target.Warp = warp;
        }
    }
}
