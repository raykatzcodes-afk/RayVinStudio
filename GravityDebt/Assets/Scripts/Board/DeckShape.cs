using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>Generated board outlines and deck patterns. BoardStyle says which numbers mean what.</summary>
    public static class DeckShape
    {
        public const int PatternCount = 7, ShapeCount = 5;
        const int Sections = 15;
        const float Thickness = 0.03f;

        public static float HalfLength(RideKind kind) => kind == RideKind.Snow ? 0.72f : kind == RideKind.Sand ? 0.66f : 0.48f;

        static float FullHalfWidth(RideKind kind) => kind == RideKind.Snow ? 0.145f : kind == RideKind.Sand ? 0.17f : 0.115f;

        /// <summary>Half the width at a point along the deck, -1 tail .. 1 nose, as a share of the widest.</summary>
        public static float Outline(int shape, float t)
        {
            float a = Mathf.Abs(t);
            float round = a < 0.7f ? 1f : Mathf.Max(0.3f, Mathf.Sqrt(Mathf.Max(0f, 1f - (a - 0.7f) * (a - 0.7f) / 0.1f)));
            switch (shape)
            {
                case 1: return t < 0f ? 1f - 0.12f * a : round;                                     // square tail
                case 2: return t > 0f ? Mathf.Lerp(1.12f, 0.2f, t * t) : Mathf.Lerp(1.12f, 0.8f, a); // fish
                case 3: return t > 0.1f ? Mathf.Lerp(1.15f, 0.45f, Mathf.Pow((t - 0.1f) / 0.9f, 2f)) : Mathf.Lerp(1.15f, 0.72f, a); // cruiser
                case 4: return t > 0.35f ? Mathf.Lerp(1.15f, 0.55f, (t - 0.35f) / 0.65f) : Mathf.Lerp(0.6f, 1.15f, (t + 1f) / 1.35f); // coffin
                default: return round;
            }
        }

        /// <summary>How far the ends curl up.</summary>
        static float Curl(RideKind kind, int shape, float t)
        {
            float start = kind == RideKind.Street ? 0.62f : 0.72f;
            float past = Mathf.Max(0f, (Mathf.Abs(t) - start) / (1f - start));
            if (kind == RideKind.Sand) return t > 0f ? 0.11f * past : 0.01f * past;
            if (kind == RideKind.Snow) return 0.09f * past * past;
            return (shape == 3 && t > 0f ? 0.02f : 0.055f) * past;
        }

        /// <summary>Deck with its underside at y = 0. UVs cover the whole deck so a pattern runs along its length.</summary>
        public static Mesh Build(RideKind kind, int shape)
        {
            float length = HalfLength(kind), width = FullHalfWidth(kind);
            var points = new Vector3[Sections * 5];
            for (int i = 0; i < Sections; i++)
            {
                float t = -1f + 2f * i / (Sections - 1);
                float half = width * Outline(shape, t);
                for (int j = 0; j < 5; j++)
                {
                    float x = (j - 2) * 0.5f;
                    float z = t * length;
                    if (shape == 2 && t < -0.7f) z += (1f - Mathf.Abs(x)) * 0.16f * length * (-t - 0.7f) / 0.3f;    // swallow tail
                    float dish = kind == RideKind.Street ? 0.008f * x * x : 0f;
                    points[i * 5 + j] = new Vector3(x * half, Curl(kind, shape, t) + dish, z);
                }
            }

            var vertices = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var triangles = new System.Collections.Generic.List<int>();
            Vector3 up = Vector3.up * Thickness;
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int first = vertices.Count;
                foreach (Vector3 v in new[] { a, b, c, d })
                {
                    vertices.Add(v);
                    uvs.Add(new Vector2(Mathf.Clamp01(v.x / (2.4f * width) + 0.5f), Mathf.Clamp01(v.z / (2f * length) + 0.5f)));
                }
                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            for (int i = 1; i < Sections; i++)
            {
                int near = (i - 1) * 5, far = i * 5;
                for (int j = 1; j < 5; j++)
                {
                    Face(points[near + j - 1] + up, points[far + j - 1] + up, points[far + j] + up, points[near + j] + up);
                    Face(points[near + j], points[far + j], points[far + j - 1], points[near + j - 1]);
                }
                Face(points[near], points[far], points[far] + up, points[near] + up);
                Face(points[near + 4] + up, points[far + 4] + up, points[far + 4], points[near + 4]);
            }
            int last = (Sections - 1) * 5;
            for (int j = 1; j < 5; j++)
            {
                Face(points[j - 1], points[j - 1] + up, points[j] + up, points[j]);
                Face(points[last + j], points[last + j] + up, points[last + j - 1] + up, points[last + j - 1]);
            }

            var mesh = new Mesh { name = "Deck", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>How much of the accent colour shows at a point. u runs across, v from tail to nose.</summary>
        public static bool IsAccent(int pattern, float u, float v)
        {
            float side = Mathf.Abs(u - 0.5f);
            switch (pattern)
            {
                case 1: return side > 0.1f && side < 0.2f;
                case 2: return v > 0.5f + (u - 0.5f) * 0.25f;
                case 3: return Mathf.Repeat(v * 5f + side * 1.6f, 1f) < 0.4f;
                case 4:
                {
                    float x = Mathf.Repeat(u * 3f, 1f) - 0.5f, y = Mathf.Repeat(v * 9f + (Mathf.Floor(u * 3f) % 2f) * 0.5f, 1f) - 0.5f;
                    return x * x + y * y < 0.09f;
                }
                case 5:
                {
                    float tongue = Mathf.Abs(Mathf.Repeat(u * 3f, 1f) - 0.5f) * 2f;             // three points licking back
                    float reach = Mathf.Abs(Mathf.Repeat(u * 1.5f + 0.25f, 1f) - 0.5f) * 0.3f;
                    return v > 0.42f + tongue * 0.3f + reach;
                }
                case 6: return Mathf.Repeat(u * 4f, 1f) < 0.16f || Mathf.Repeat(v * 11f, 1f) < 0.16f;
                default: return false;
            }
        }

        public static Texture2D Paint(BoardStyle style)
        {
            const int wide = 32, tall = 128;
            var texture = new Texture2D(wide, tall, TextureFormat.RGBA32, false)
            { name = "Deck Pattern", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var pixels = new Color[wide * tall];
            for (int y = 0; y < tall; y++)
                for (int x = 0; x < wide; x++)
                {
                    float u = (x + 0.5f) / wide, v = (y + 0.5f) / tall;
                    Color c = IsAccent(style.Pattern, u, v) ? style.Accent : style.Deck;
                    // Planks: a few broad bands, slightly lighter or darker.
                    float shade = 0.9f + 0.1f * Mathf.Repeat(Mathf.Floor(v * 7f) * 0.38f + Mathf.Floor(u * 4f) * 0.62f, 1f);
                    pixels[y * wide + x] = new Color(c.r * shade, c.g * shade, c.b * shade, 1f);
                }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            return texture;
        }
    }
}
