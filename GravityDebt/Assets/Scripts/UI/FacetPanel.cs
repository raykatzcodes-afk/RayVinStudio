using UnityEngine;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    public enum PanelStyle { Plank, Stone, Parchment, Block }

    /// <summary>
    /// A hard-edged panel drawn as flat-coloured facets: rough boards, a slab in cut stones, torn parchment, or a
    /// bevelled block for buttons. No textures, so it stays sharp at any size. The same seed gives the same shape.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FacetPanel : MaskableGraphic
    {
        const float BoardHeight = 62f, StoneRim = 14f, StoneLength = 78f;
        static readonly Vector2 light = new Vector2(-0.5f, 0.866f);

        // Reused by every panel; meshes are only ever built on the main thread.
        static readonly Vector2[] outer = new Vector2[8], inner = new Vector2[8];

        PanelStyle style;
        int seed;

        public void Configure(PanelStyle newStyle, int newSeed)
        {
            style = newStyle;
            seed = newSeed;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (r.width < 1f || r.height < 1f) return;
            switch (style)
            {
                case PanelStyle.Plank: Plank(vh, r); break;
                case PanelStyle.Stone: Stone(vh, r); break;
                case PanelStyle.Parchment: Parchment(vh, r); break;
                default: Block(vh, r); break;
            }
        }

        void Plank(VertexHelper vh, Rect r)
        {
            Box(vh, r.xMin + 8f, r.yMin + 2f, r.xMax - 8f, r.yMax - 2f, Shade(color, 0.45f));
            int boards = Mathf.Max(1, Mathf.RoundToInt(r.height / BoardHeight));
            float height = r.height / boards;
            for (int i = 0; i < boards; i++)
            {
                float bottom = r.yMin + i * height + 1f, top = r.yMin + (i + 1) * height - 1f;
                float left = r.xMin + Rand(i, 0) * 7f, right = r.xMax - Rand(i, 1) * 7f;
                float bevel = Mathf.Min(5f, height * 0.2f), slant = (Rand(i, 2) - 0.5f) * 16f;
                float tint = 0.93f + 0.13f * Rand(i, 3);
                float first = Mathf.Lerp(left, right, 0.2f + 0.2f * Rand(i, 4));
                float second = Mathf.Lerp(left, right, 0.6f + 0.25f * Rand(i, 5));
                float low = bottom + bevel, high = top - bevel;

                Quad(vh, new Vector2(left, low), new Vector2(left + slant * 0.2f, high), new Vector2(first + slant, high),
                    new Vector2(first, low), Shade(color, tint));
                Quad(vh, new Vector2(first, low), new Vector2(first + slant, high), new Vector2(second - slant, high),
                    new Vector2(second, low), Shade(color, tint * 1.05f));
                Quad(vh, new Vector2(second, low), new Vector2(second - slant, high), new Vector2(right, high),
                    new Vector2(right, low), Shade(color, tint * 0.97f));
                Quad(vh, new Vector2(left + slant * 0.2f, high), new Vector2(left + bevel, top), new Vector2(right - bevel, top),
                    new Vector2(right, high), Shade(color, tint * 1.32f));
                Quad(vh, new Vector2(left + bevel, bottom), new Vector2(left, low), new Vector2(right, low),
                    new Vector2(right - bevel, bottom), Shade(color, tint * 0.66f));

                if (height < 30f) continue;
                float middle = (bottom + top) * 0.5f;
                Nail(vh, left + 13f, middle);
                Nail(vh, right - 13f, middle);
            }
        }

        void Nail(VertexHelper vh, float x, float y)
        {
            const float size = 4f;
            Color dark = Shade(color, 0.4f), bright = Shade(color, 1.6f);
            Triangle(vh, new Vector2(x - size, y), new Vector2(x, y + size), new Vector2(x + size, y), bright);
            Triangle(vh, new Vector2(x - size, y), new Vector2(x + size, y), new Vector2(x, y - size), dark);
        }

        void Stone(VertexHelper vh, Rect r)
        {
            float rim = Mathf.Min(StoneRim, r.height * 0.2f);
            Vector2 centre = r.center + new Vector2((Rand(1, 0) - 0.5f) * r.width * 0.3f, (Rand(1, 1) - 0.5f) * r.height * 0.3f);
            Vector2 a = new Vector2(r.xMin + 3f, r.yMin + 3f), b = new Vector2(r.xMin + 3f, r.yMax - 3f);
            Vector2 c = new Vector2(r.xMax - 3f, r.yMax - 3f), d = new Vector2(r.xMax - 3f, r.yMin + 3f);
            Triangle(vh, a, b, centre, Shade(color, 1.03f));
            Triangle(vh, b, c, centre, Shade(color, 1.07f));
            Triangle(vh, c, d, centre, Shade(color, 0.98f));
            Triangle(vh, d, a, centre, Shade(color, 0.93f));

            Color stone = UiFactory.Stone;
            stone.a = color.a;
            int across = Mathf.Max(2, Mathf.RoundToInt(r.width / StoneLength));
            int up = Mathf.Max(1, Mathf.RoundToInt((r.height - 2f * rim) / StoneLength));
            float wide = r.width / across, tall = (r.height - 2f * rim) / up;
            for (int i = 0; i < across; i++)
            {
                float x = r.xMin + i * wide;
                Cobble(vh, x, r.yMax - rim - 3f * Rand(i, 6), x + wide, r.yMax, Shade(stone, 0.95f + 0.2f * Rand(i, 7)));
                Cobble(vh, x, r.yMin, x + wide, r.yMin + rim + 3f * Rand(i, 8), Shade(stone, 0.8f + 0.2f * Rand(i, 9)));
            }
            for (int i = 0; i < up; i++)
            {
                float y = r.yMin + rim + i * tall;
                Cobble(vh, r.xMin, y, r.xMin + rim + 3f * Rand(i, 10), y + tall, Shade(stone, 0.92f + 0.2f * Rand(i, 11)));
                Cobble(vh, r.xMax - rim - 3f * Rand(i, 12), y, r.xMax, y + tall, Shade(stone, 0.82f + 0.2f * Rand(i, 13)));
            }
        }

        static void Cobble(VertexHelper vh, float x0, float y0, float x1, float y1, Color tint)
        {
            x0 += 1f; y0 += 1f; x1 -= 1f; y1 -= 1f;
            Box(vh, x0, y0, x1, y1, tint);
            Quad(vh, new Vector2(x0, y1), new Vector2(x1, y1), new Vector2(x1 - 4f, y1 - 4f), new Vector2(x0 + 4f, y1 - 4f),
                Shade(tint, 1.25f));
            Quad(vh, new Vector2(x0, y0), new Vector2(x0 + 4f, y0 + 3f), new Vector2(x1 - 4f, y0 + 3f), new Vector2(x1, y0),
                Shade(tint, 0.7f));
        }

        void Parchment(VertexHelper vh, Rect r)
        {
            Box(vh, r.xMin + 5f, r.yMin - 4f, r.xMax + 4f, r.yMax - 5f, new Color(0.1f, 0.06f, 0.03f, 0.5f * color.a));
            Vector2 centre = r.center + new Vector2(r.width * 0.12f, r.height * 0.1f);
            int across = Mathf.Max(2, Mathf.RoundToInt(r.width / 90f)), up = Mathf.Max(2, Mathf.RoundToInt(r.height / 90f));
            int total = 2 * (across + up);
            Vector2 previous = Edge(r, 0, across, up);
            for (int i = 1; i <= total; i++)
            {
                Vector2 next = Edge(r, i % total, across, up);
                Triangle(vh, previous, next, centre, Shade(color, 0.965f + 0.06f * Rand(i, 14)));
                // A darker, worn margin.
                Vector2 inPrevious = Vector2.MoveTowards(previous, centre, 5f), inNext = Vector2.MoveTowards(next, centre, 5f);
                Quad(vh, previous, next, inNext, inPrevious, Shade(color, 0.76f + 0.08f * Rand(i, 15)));
                previous = next;
            }
        }

        /// <summary>Point i on a slightly torn outline, clockwise from the bottom left.</summary>
        Vector2 Edge(Rect r, int i, int across, int up)
        {
            float tear = Rand(i, 16) * 5f;
            if (i < up) return new Vector2(r.xMin + tear, Mathf.Lerp(r.yMin, r.yMax, (float)i / up));
            i -= up;
            if (i < across) return new Vector2(Mathf.Lerp(r.xMin, r.xMax, (float)i / across), r.yMax - tear);
            i -= across;
            if (i < up) return new Vector2(r.xMax - tear, Mathf.Lerp(r.yMax, r.yMin, (float)i / up));
            i -= up;
            return new Vector2(Mathf.Lerp(r.xMax, r.xMin, (float)i / across), r.yMin + tear);
        }

        void Block(VertexHelper vh, Rect r)
        {
            float size = Mathf.Min(r.width, r.height), bevel = Mathf.Min(6f, size * 0.14f);
            Octagon(outer, r, Mathf.Min(13f, size * 0.24f));
            Octagon(inner, new Rect(r.x + bevel, r.y + bevel, r.width - 2f * bevel, r.height - 2f * bevel), Mathf.Min(10f, size * 0.18f));
            Vector2 centre = r.center + new Vector2(r.width * (Rand(0, 17) - 0.5f) * 0.4f, r.height * 0.1f);
            for (int i = 0; i < 8; i++)
            {
                int next = (i + 1) % 8;
                Vector2 along = (outer[next] - outer[i]).normalized;
                var normal = new Vector2(-along.y, along.x);
                Quad(vh, outer[i], outer[next], inner[next], inner[i], Shade(color, 1f + 0.36f * Vector2.Dot(normal, light)));
                Triangle(vh, inner[i], inner[next], centre, Shade(color, 0.97f + 0.06f * Rand(i, 18)));
            }
        }

        /// <summary>Clockwise from the left side's lower corner. Each corner is cut by a slightly different amount.</summary>
        void Octagon(Vector2[] into, Rect r, float cut)
        {
            float a = cut * (0.7f + 0.6f * Rand(0, 19)), b = cut * (0.7f + 0.6f * Rand(1, 19));
            float c = cut * (0.7f + 0.6f * Rand(2, 19)), d = cut * (0.7f + 0.6f * Rand(3, 19));
            into[0] = new Vector2(r.xMin, r.yMin + a);
            into[1] = new Vector2(r.xMin, r.yMax - b);
            into[2] = new Vector2(r.xMin + b, r.yMax);
            into[3] = new Vector2(r.xMax - c, r.yMax);
            into[4] = new Vector2(r.xMax, r.yMax - c);
            into[5] = new Vector2(r.xMax, r.yMin + d);
            into[6] = new Vector2(r.xMax - d, r.yMin);
            into[7] = new Vector2(r.xMin + a, r.yMin);
        }

        /// <summary>0..1, fixed for this panel, index and channel.</summary>
        float Rand(int index, int channel)
        {
            unchecked
            {
                uint h = (uint)(seed * 374761393 + index * 668265263 + channel * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        static Color Shade(Color c, float amount) =>
            new Color(Mathf.Clamp01(c.r * amount), Mathf.Clamp01(c.g * amount), Mathf.Clamp01(c.b * amount), c.a);

        static void Box(VertexHelper vh, float x0, float y0, float x1, float y1, Color tint) =>
            Quad(vh, new Vector2(x0, y0), new Vector2(x0, y1), new Vector2(x1, y1), new Vector2(x1, y0), tint);

        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int start = vh.currentVertCount;
            Color32 flat = tint;
            vh.AddVert(a, flat, Vector2.zero);
            vh.AddVert(b, flat, Vector2.zero);
            vh.AddVert(c, flat, Vector2.zero);
            vh.AddVert(d, flat, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }

        static void Triangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int start = vh.currentVertCount;
            Color32 flat = tint;
            vh.AddVert(a, flat, Vector2.zero);
            vh.AddVert(b, flat, Vector2.zero);
            vh.AddVert(c, flat, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
        }
    }
}
