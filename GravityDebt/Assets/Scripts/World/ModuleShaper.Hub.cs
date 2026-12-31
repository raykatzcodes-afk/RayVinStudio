using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>Square parks: ramps on every side but the ways in and out.</summary>
    public static partial class ModuleShaper
    {
        const float HubSlab = 2.4f, CurbHeight = 0.35f, CurbWidth = 0.5f;

        static void ShapeHub(ModuleShape s, RouteModule m, RouteModule previous, RouteModule next)
        {
            float half = m.HubHalf;
            if (m.Bowl) ShapeBowl(s, m);
            else
            {
                s.Solid.Quad(new Vector3(-half, 0f, 0f), new Vector3(-half, 0f, half * 2f), new Vector3(half, 0f, half * 2f), new Vector3(half, 0f, 0f), Vector3.up);
                int n = Mathf.CeilToInt(half * 2f / 2.4f);
                s.VisualOf(Surface.Ground).Sheet(n + 1, n + 1, (r, c) => new Vector3((c * 2f / n - 1f) * half, 0f, r * 2f / n * half));
            }

            // Slab sides, then a tapering foundation of block stone.
            float hang = Hang(m, 9f);
            var stone = s.VisualOf(m.Look == Look.Neon ? Surface.Edge : Surface.Masonry);
            for (int q = 0; q < 4; q++)
            {
                Vector3 a = Quarter(m, q, half, 0f), b = Quarter(m, q, half, half * 2f), outward = Quarter(m, q, half + 1f, half) - Quarter(m, q, half, half);
                Vector3 down = Vector3.down * SolidDepth, low = Vector3.down * HubSlab;
                s.Solid.Quad(a, b, b + down, a + down, outward);
                stone.Blocks(a, b, b + low, a + low, outward, 0.8f, 1.8f);
                Vector3 centre = new Vector3(0f, 0f, half);
                Vector3 In(Vector3 p, float k) => centre + new Vector3((p.x - centre.x) * k, p.y, (p.z - centre.z) * k);
                Vector3 a1 = In(a, 0.95f) + low, b1 = In(b, 0.95f) + low, a2 = In(a, 0.4f) + low + Vector3.down * hang, b2 = In(b, 0.4f) + low + Vector3.down * hang;
                stone.Blocks(a1, b1, b2, a2, outward + Vector3.down * 0.5f, 1.8f, 3f, 0.15f);
            }
            stone.Quad(Quarter(m, 0, half, 0f) + Vector3.down * HubSlab, Quarter(m, 0, half, half * 2f) + Vector3.down * HubSlab,
                Quarter(m, 2, half, 0f) + Vector3.down * HubSlab, Quarter(m, 2, half, half * 2f) + Vector3.down * HubSlab, Vector3.down);

            // Quarter turns from entry direction: 0 right, 1 back, 2 left, 3 front.
            var ramp = new RouteModule { Look = m.Look, Length = half * 2f };
            for (int q = 0; q < 4; q++)
            {
                var part = new ModuleShape();
                bool entry = q == 1 && previous != null;
                bool exit = next != null && q == (m.Turn == 0 ? 3 : m.Turn > 0 ? 0 : 2);
                if (entry) OpenSide(part, half, m.EntryHalf, previous, true);
                else if (exit) OpenSide(part, half, m.ExitHalf, next, false);
                else
                {
                    var run = new EdgeRun
                    {
                        Shape = part, Module = ramp, Side = 1f, Base = z => new Vector3(half, 0f, z),
                        Fine = new List<float> { 0f, half, half * 2f }, Coarse = Rows(Array.Empty<Vector2>(), 0f, half * 2f, 1f, 2.3f)
                    };
                    ShapeRamp(run, QuarterFine, QuarterCoarse, z => 1f);
                }
                int turn = q;
                Merge(s, part, p => Quarter(m, turn, p.x, p.z) + Vector3.up * p.y);
            }

            // Pillars close the outside corners between two ramps.
            Vector2 lip = QuarterFine[QuarterFine.Length - 1];
            float reach = lip.x + Platform;
            for (int q = 0; q < 4; q++)
            {
                Vector3 p = Quarter(m, q, half, half * 2f), o = Quarter(m, q, half + reach, half * 2f + reach);
                // Leave out the pair beside a way in or out, where the lane's own side line comes in.
                if (previous != null && p.z < 1f) continue;
                if (next != null && (m.Turn == 0 ? p.z > half : p.x * m.Turn > 0f)) continue;
                var min = new Vector3(Mathf.Min(p.x, o.x), -HubSlab, Mathf.Min(p.z, o.z));
                var max = new Vector3(Mathf.Max(p.x, o.x), lip.y, Mathf.Max(p.z, o.z));
                s.Both(m.Look == Look.Neon ? Surface.Edge : Surface.Masonry, b => b.Box(min, max));
            }

            if (m.Kind == ModuleKind.Exit) Gate(s, DistrictGenerator.GateZ(m), 0f, 4.2f);
        }

        /// <summary>A point given in a frame where the wanted side is on the right, turned back into the hub.</summary>
        static Vector3 Quarter(RouteModule m, int turn, float x, float z)
        {
            z -= m.HubHalf;
            switch (turn)
            {
                case 0: return new Vector3(x, 0f, z + m.HubHalf);
                case 1: return new Vector3(z, 0f, -x + m.HubHalf);
                case 2: return new Vector3(-x, 0f, -z + m.HubHalf);
                default: return new Vector3(-z, 0f, x + m.HubHalf);
            }
        }

        /// <summary>
        /// A lane-wide mouth in the right-hand side. Short curbs fill what is left, except where the neighbour's side
        /// line runs out level with the park.
        /// </summary>
        static void OpenSide(ModuleShape s, float half, float mouth, RouteModule neighbour, bool isEntry)
        {
            // In this frame z falls away to the rider's right on the way out and to the rider's left on the way in.
            EdgeKind low = isEntry ? neighbour.Left : neighbour.Right, high = isEntry ? neighbour.Right : neighbour.Left;
            if (low != EdgeKind.Terrace) MouthCurb(s, half, 0f, half - mouth);
            if (high != EdgeKind.Terrace) MouthCurb(s, half, half + mouth, half * 2f);
        }

        static void MouthCurb(ModuleShape s, float half, float z0, float z1)
        {
            if (z1 - z0 < 0.5f) return;
            s.Both(Surface.Edge, b => b.Box(new Vector3(half - CurbWidth, -0.1f, z0), new Vector3(half, CurbHeight, z1)));
            float x = half - CurbWidth + 0.1f;
            var line = new[] { new Vector3(x, CurbHeight, z0), new Vector3(x, CurbHeight, z1) };
            s.VisualOf(Surface.Rail).Bar(line, 0.045f);
            s.Grind(line);
        }

        static void Merge(ModuleShape into, ModuleShape part, Func<Vector3, Vector3> move)
        {
            into.Solid.Append(part.Solid, move);
            foreach (var pair in part.Visual) into.VisualOf(pair.Key).Append(pair.Value, move);
            foreach (var line in part.GrindLines) into.Grind(Array.ConvertAll(line, p => move(p)));
        }

        static void ShapeBowl(ModuleShape s, RouteModule m)
        {
            float half = m.HubHalf, radius = Mathf.Min(8.5f, half - 4f);
            const float depth = 1.5f, wall = 3.4f;
            float angle = Mathf.Acos(1f - depth / wall), floor = radius - wall * Mathf.Sin(angle);
            var centre = new Vector3(0f, 0f, half);
            Vector3[] corners = { new Vector3(-half, 0f, -half), new Vector3(half, 0f, -half), new Vector3(half, 0f, half), new Vector3(-half, 0f, half) };

            void Draw(MeshBuilder bowl, MeshBuilder apron, int perSide, int steps)
            {
                // Spokes aim at evenly spaced points round the square, corners included, so the apron fills it exactly.
                var rim = new List<Vector3>();
                for (int side = 0; side < 4; side++)
                    for (int i = 0; i < perSide; i++) rim.Add(Vector3.Lerp(corners[side], corners[(side + 1) % 4], i / (float)perSide));
                rim.Add(rim[0]);
                // Rings from the middle outwards: (radius, height).
                var rings = new List<Vector2> { new Vector2(0f, -depth), new Vector2(floor * 0.5f, -depth) };
                for (int i = 0; i <= steps; i++)
                {
                    float a = angle * i / steps;
                    rings.Add(new Vector2(floor + wall * Mathf.Sin(a), i == steps ? 0f : -depth + wall * (1f - Mathf.Cos(a))));
                }
                Vector3 OnRing(Vector2 ring, int spoke) => centre + rim[spoke].normalized * ring.x + Vector3.up * ring.y;
                bowl.Grid(rings.Count, rim.Count, (r, c) => OnRing(rings[r], c), Vector3.up);
                var last = rings[rings.Count - 1];
                apron.Grid(3, rim.Count, (r, c) => Vector3.Lerp(OnRing(last, c), centre + rim[c], r * 0.5f), Vector3.up);
                if (bowl == s.Solid) return;
                var coping = new Vector3[rim.Count];
                for (int i = 0; i < coping.Length; i++) coping[i] = OnRing(last, i) + Vector3.up * 0.02f;
                s.VisualOf(Surface.Rail).Bar(coping, 0.06f);
                s.Grind(coping);
            }
            Draw(s.Solid, s.Solid, 16, 10);
            Draw(s.VisualOf(Surface.Ramp), s.VisualOf(Surface.Ground), 6, 5);
        }
    }
}
