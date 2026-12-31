using UnityEngine;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>Slab: large dark surfaces. Card: bright choices. Block: anything that can be pressed, and small tags.</summary>
    public enum PanelStyle { Slab, Card, Block }

    /// <summary>
    /// One cut-cornered shape with a lit bevel, a face that darkens downwards and a drop shadow, drawn as coloured triangles so
    /// it is sharp at any size. The styles differ only in proportion.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FacetPanel : MaskableGraphic
    {
        static readonly Vector2 light = new Vector2(-0.35f, 0.937f);

        // Reused by every panel; meshes are only ever built on the main thread.
        static readonly Vector2[] outer = new Vector2[8], inner = new Vector2[8];

        PanelStyle style;
        Color rim = Color.clear;

        public void Configure(PanelStyle newStyle)
        {
            style = newStyle;
            SetVerticesDirty();
        }

        /// <summary>Replaces the bevel with a bright edge, to show the highlight. Clear for none.</summary>
        public Color Rim
        {
            get => rim;
            set
            {
                if (rim == value) return;
                rim = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (r.width < 1f || r.height < 1f) return;
            Draw(vh, r);
        }

        void Draw(VertexHelper vh, Rect r)
        {
            float size = Mathf.Min(r.width, r.height);
            float cut = Mathf.Min(style == PanelStyle.Slab ? 24f : style == PanelStyle.Card ? 20f : 12f, size * 0.26f);
            float bevel = Mathf.Min(style == PanelStyle.Block ? 3f : 4f, size * 0.12f);
            if (color.a > 0.8f)
            {
                float drop = style == PanelStyle.Block ? 4f : 9f;
                Octagon(outer, new Rect(r.x - 1f, r.y - drop, r.width + 2f, r.height), cut);
                Fill(vh, outer, new Color(0.05f, 0.03f, 0.05f, 0.38f * color.a), 0f);
            }

            Octagon(outer, r, cut);
            Octagon(inner, new Rect(r.x + bevel, r.y + bevel, r.width - 2f * bevel, r.height - 2f * bevel), cut - bevel * 0.45f);
            for (int i = 0; i < 8; i++)
            {
                int next = (i + 1) % 8;
                Vector2 along = (outer[next] - outer[i]).normalized;
                float facing = Vector2.Dot(new Vector2(-along.y, along.x), light);
                Color edge = rim.a > 0f ? new Color(rim.r, rim.g, rim.b, rim.a * color.a) : Tone(color, facing * (facing > 0f ? 0.2f : 0.3f));
                Quad(vh, outer[i], outer[next], inner[next], inner[i], edge);
            }
            Fill(vh, inner, color, style == PanelStyle.Block ? 0.055f : 0.04f);
        }

        /// <summary>An octagon, lighter at the top than the bottom by twice the given amount.</summary>
        static void Fill(VertexHelper vh, Vector2[] shape, Color tint, float gradient)
        {
            int start = vh.currentVertCount;
            Color32 top = Tone(tint, gradient), bottom = Tone(tint, -gradient * 1.6f);
            float middle = (shape[2].y + shape[7].y) * 0.5f;
            for (int i = 0; i < 8; i++) vh.AddVert(shape[i], shape[i].y > middle ? top : bottom, Vector2.zero);
            for (int i = 1; i < 7; i++) vh.AddTriangle(start, start + i, start + i + 1);
        }

        /// <summary>Clockwise from the lower corner of the left side.</summary>
        static void Octagon(Vector2[] into, Rect r, float cut)
        {
            into[0] = new Vector2(r.xMin, r.yMin + cut);
            into[1] = new Vector2(r.xMin, r.yMax - cut);
            into[2] = new Vector2(r.xMin + cut, r.yMax);
            into[3] = new Vector2(r.xMax - cut, r.yMax);
            into[4] = new Vector2(r.xMax, r.yMax - cut);
            into[5] = new Vector2(r.xMax, r.yMin + cut);
            into[6] = new Vector2(r.xMax - cut, r.yMin);
            into[7] = new Vector2(r.xMin + cut, r.yMin);
        }

        /// <summary>Towards white for positive amounts and black for negative, which also works on very dark colours.</summary>
        static Color Tone(Color c, float amount)
        {
            Color mixed = Color.Lerp(c, amount > 0f ? Color.white : Color.black, Mathf.Abs(amount));
            mixed.a = c.a;
            return mixed;
        }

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
    }
}
