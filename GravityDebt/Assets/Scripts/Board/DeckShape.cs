using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>Generated board outlines and deck patterns. BoardStyle says which numbers mean what.</summary>
    public static class DeckShape
    {
        public const int PatternCount = 7, ShapeCount = 5;
        /// <summary>Deck without its curl, underside to grip.</summary>
        public const float Thickness = 0.036f;
        const int Sections = 19, Across = 6;
        // The texture holds three strips side by side: the pattern for the underside, the grip, and the glued plies.
        const float GripStart = 0.5f, PlyStart = 0.75f;

        public static float HalfLength(RideKind kind) => kind == RideKind.Snow ? 0.76f : kind == RideKind.Sand ? 0.7f : 0.5f;

        public static float HalfWidth(RideKind kind) => kind == RideKind.Snow ? 0.155f : kind == RideKind.Sand ? 0.18f : 0.13f;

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

        /// <summary>How far the ends curl up, t from -1 tail to 1 nose.</summary>
        public static float Curl(RideKind kind, int shape, float t)
        {
            float start = kind == RideKind.Street ? 0.58f : 0.68f;
            float past = Mathf.Max(0f, (Mathf.Abs(t) - start) / (1f - start));
            if (kind == RideKind.Sand) return t > 0f ? 0.14f * past * Mathf.Lerp(0.5f, 1f, past) : 0.015f * past;
            if (kind == RideKind.Snow) return 0.12f * past * past;
            float kick = t > 0f ? shape == 3 ? 0.03f : 0.092f : 0.08f;
            return kick * past * Mathf.Lerp(0.55f, 1f, past);
        }

        /// <summary>Deck with its underside at y = 0: concave, with the edges of its plies showing.</summary>
        public static Mesh Build(RideKind kind, int shape)
        {
            float length = HalfLength(kind), width = HalfWidth(kind);
            int row = Across + 1;
            var points = new Vector3[Sections * row];
            for (int i = 0; i < Sections; i++)
            {
                float t = -1f + 2f * i / (Sections - 1);
                float half = width * Outline(shape, t);
                for (int j = 0; j < row; j++)
                {
                    float x = j * 2f / Across - 1f, z = t * length;
                    if (shape == 2 && t < -0.7f) z += (1f - Mathf.Abs(x)) * 0.16f * length * (-t - 0.7f) / 0.3f;    // swallow tail
                    float dish = kind == RideKind.Street ? 0.016f * x * x * (1f - 0.5f * t * t) : 0.004f * x * x;
                    points[i * row + j] = new Vector3(x * half, Curl(kind, shape, t) + dish, z);
                }
            }

            var vertices = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var triangles = new System.Collections.Generic.List<int>();
            Vector3 up = Vector3.up * Thickness;
            void Corner(Vector3 v, Vector2 uv) { vertices.Add(v); uvs.Add(uv); }
            void Join()
            {
                int first = vertices.Count - 4;
                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            float Along(Vector3 v) => Mathf.Clamp(v.z / (2f * length) + 0.5f, 0.002f, 0.998f);
            float Side(Vector3 v) => Mathf.Clamp(v.x / (2.4f * width) + 0.5f, 0.01f, 0.99f);
            void Under(Vector3 v) => Corner(v, new Vector2(Side(v) * GripStart, Along(v)));
            void Top(Vector3 v) => Corner(v + up, new Vector2(Mathf.Lerp(GripStart, PlyStart, Side(v)), Along(v)));
            void Edge(Vector3 a, Vector3 b)
            {
                Corner(a, new Vector2(PlyStart + 0.004f, Along(a)));
                Corner(b, new Vector2(PlyStart + 0.004f, Along(b)));
                Corner(b + up, new Vector2(0.997f, Along(b)));
                Corner(a + up, new Vector2(0.997f, Along(a)));
                Join();
            }
            for (int i = 1; i < Sections; i++)
            {
                int near = (i - 1) * row, far = i * row;
                for (int j = 1; j < row; j++)
                {
                    Top(points[near + j - 1]); Top(points[far + j - 1]); Top(points[far + j]); Top(points[near + j]); Join();
                    Under(points[near + j]); Under(points[far + j]); Under(points[far + j - 1]); Under(points[near + j - 1]); Join();
                }
                Edge(points[far], points[near]);
                Edge(points[near + Across], points[far + Across]);
            }
            int last = (Sections - 1) * row;
            for (int j = 1; j < row; j++)
            {
                Edge(points[j - 1], points[j]);
                Edge(points[last + j], points[last + j - 1]);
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
            const int wide = 128, tall = 256;
            var texture = new Texture2D(wide, tall, TextureFormat.RGBA32, false)
            { name = "Deck Pattern", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var pixels = new Color[wide * tall];
            Color maple = new Color(0.93f, 0.76f, 0.5f), grip = new Color(0.2f, 0.19f, 0.24f);
            Color[] plies = { style.Deck, maple, style.Accent, maple, maple * 0.86f, maple };
            uint noise = 77u;
            for (int y = 0; y < tall; y++)
                for (int x = 0; x < wide; x++)
                {
                    float across = (x + 0.5f) / wide, v = (y + 0.5f) / tall;
                    noise = noise * 1664525u + 1013904223u;
                    float speck = (noise >> 24) / 255f;
                    Color c;
                    float shade;
                    if (across < GripStart)
                    {
                        float u = across / GripStart;
                        c = IsAccent(style.Pattern, u, v) ? style.Accent : style.Deck;
                        // A few broad bands, slightly lighter or darker, like brushed paint.
                        shade = 0.92f + 0.08f * Mathf.Repeat(Mathf.Floor(v * 9f) * 0.38f + Mathf.Floor(u * 5f) * 0.62f, 1f);
                    }
                    else if (across < PlyStart)
                    {
                        // A strip cut out of the grip between the feet shows the painted wood.
                        float cut = Mathf.Abs(v - 0.5f + (across - 0.625f) * 0.35f);
                        c = cut < 0.022f ? style.Deck : cut > 0.032f && cut < 0.042f ? style.Accent : grip;
                        shade = 0.88f + 0.24f * speck * speck;
                    }
                    else
                    {
                        c = plies[Mathf.Min((int)((across - PlyStart) / (1f - PlyStart) * plies.Length), plies.Length - 1)];
                        shade = 0.95f + 0.05f * speck;
                    }
                    pixels[y * wide + x] = new Color(c.r * shade, c.g * shade, c.b * shade, 1f);
                }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            return texture;
        }
    }
}
