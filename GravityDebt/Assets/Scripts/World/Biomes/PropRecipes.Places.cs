using UnityEngine;
using static GravityDebt.World.Swatch;

namespace GravityDebt.World
{
    internal static partial class PropRecipes
    {
        static void Door(PropBuilder k, float x, float z, float h = 1.5f)
        {
            k.Box(Dark, x, 0, z, 0.95f, h + 0.12f, 0.1f);
            k.Box(Plank, x, 0, z + 0.05f, 0.7f, h, 0.1f);
        }

        static void Window(PropBuilder k, float x, float y, float z, float w = 0.5f)
        {
            k.Box(Wood, x, y, z, w + 0.2f, w + 0.25f, 0.08f);
            k.Box(Glow, x, y + 0.1f, z + 0.03f, w, w, 0.08f);
        }

        /// <summary>Corner posts and a cross-brace on the front of a w x h x d room.</summary>
        static void Timbers(PropBuilder k, float y, float w, float h, float d, float lean)
        {
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    k.Bar(Wood, sx * w / 2, y, sz * d / 2, sx * w / 2 + lean, y + h, sz * d / 2, 0.13f);
            foreach (float sz in new[] { -1f, 1f }) k.Bar(Wood, -w / 2 + lean, y + h, sz * d / 2, w / 2 + lean, y + h, sz * d / 2, 0.12f);
            k.Bar(Wood, w * 0.12f, y, d / 2 + 0.02f, w / 2, y + h, d / 2 + 0.02f, 0.07f);
        }

        static void AddBuildings()
        {
            Add("cottage", 3.1f, k =>
            {
                k.Box(Stone, 0, 0, 0, 3.7f, 0.5f, 3.3f, 0.97f);
                k.Box(Pale, 0, 0.5f, 0, 3.4f, 1.7f, 3f, 1f, 0.06f);
                Timbers(k, 0.45f, 3.4f, 1.75f, 3f, 0.06f);
                k.Gable(Roof, Pale, 0.06f, 2.2f, 0, 3.5f, 1.9f, 3.1f);
                Door(k, -0.6f, 1.68f); Window(k, 0.85f, 1.1f, 1.52f);
                k.Box(Stone, -1.1f, 2.4f, -0.8f, 0.6f, 2.1f, 0.6f, 0.85f);
            });
            Add("crookhouse", 3.3f, k =>
            {
                float l = k.R(0.12f, 0.3f) * (k.Chance(0.5f) ? 1 : -1);
                k.Box(Stone, 0, 0, 0, 3f, 2.2f, 2.8f, 0.98f);
                k.Box(Pale, 0, 2.2f, 0.1f, 3.6f, 2.1f, 3.3f, 1f, l);
                Timbers(k, 2.2f, 3.6f, 2.1f, 3.3f, l);
                k.Gable(Roof, Pale, l, 4.3f, 0.1f, 3.7f, 2.6f, 3.4f, 0.3f);
                Door(k, 0.6f, 1.42f); Window(k, -0.8f, 0.9f, 1.4f); Window(k, l * 0.5f - 0.9f, 2.9f, 1.76f); Window(k, l * 0.5f, 2.9f, 1.76f, 0.4f);
                k.Box(Stone, 1f, 4.2f, -0.9f, 0.6f, 2.9f, 0.6f, 0.8f, 0.1f);
            });
            Add("stilthut", 3.1f, k =>
            {
                foreach (float x in new[] { -1.4f, 1.4f }) foreach (float z in new[] { -1.2f, 1.2f }) k.Bar(Wood, x * 1.15f, -1.5f, z * 1.1f, x, 2f, z, 0.15f, 0.12f, 5);
                k.Box(Plank, 0, 1.9f, 0.1f, 3.8f, 0.2f, 3.6f);
                k.Box(Plank, 0, 2.1f, -0.2f, 2.8f, 1.6f, 2.4f, 0.94f);
                k.Box(Dark, 0.4f, 2.1f, 0.98f, 0.7f, 1.2f, 0.1f); Window(k, -0.7f, 2.6f, 0.97f, 0.4f);
                k.Post(Roof, 0, 3.6f, -0.2f, 2.3f, 0.2f, 1.8f, 7);
                for (int i = 0; i < 5; i++) k.Bar(Wood, 1.2f, i * 0.4f, 2.2f, 1.8f, i * 0.4f, 2.2f, 0.05f);
                k.Bar(Wood, 1.2f, -0.2f, 2.3f, 1.2f, 2.1f, 1.9f, 0.06f); k.Bar(Wood, 1.8f, -0.2f, 2.3f, 1.8f, 2.1f, 1.9f, 0.06f);
            });
            Add("windmill", 4.1f, k =>
            {
                k.Post(Stone, 0, 0, 0, 2.1f, 1.9f, 1.4f, 8); k.Post(Pale, 0, 1.4f, 0, 1.85f, 1.25f, 4.4f, 8);
                k.Post(Roof, 0, 5.8f, 0, 1.65f, 0f, 1.7f, 8);
                k.Box(Dark, 0, 0, 1.95f, 1f, 1.7f, 0.3f); Window(k, 0, 3f, 1.6f);
                k.Bar(Wood, 0, 5.2f, 1f, 0, 5.2f, 2.3f, 0.16f);
                k.Moving(MotionKind.Spin, V(0, 5.2f, 2.35f), 22f, 0f, m =>
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * 90 * Mathf.Deg2Rad + 0.3f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        Vector3 d = V(c, s, 0), n = V(-s, c, 0);
                        m.Bar(Wood, V(0, 0, 0), d * 3.3f, 0.09f, 0.06f);
                        m.Sheet(Accent, d * 0.9f, d * 3.2f, d * 3.2f + n * 0.75f + V(0, 0, 0.15f), d * 0.9f + n * 0.75f + V(0, 0, 0.15f));
                    }
                });
            });
            Add("lookout", 2.1f, k =>
            {
                foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) k.Bar(Wood, x * 1.2f, 0, z * 1.2f, x * 0.9f, 5f, z * 0.9f, 0.16f, 0.13f, 5);
                for (int i = 0; i < 3; i++) { k.Bar(Wood, -1.1f, 0.5f + i * 1.5f, 1.1f, 1f, 1.9f + i * 1.5f, 1f, 0.07f); k.Bar(Wood, -1.1f, 0.5f + i * 1.5f, -1.1f, 1f, 1.9f + i * 1.5f, -1f, 0.07f); }
                k.Box(Plank, 0, 4.9f, 0, 2.5f, 0.2f, 2.5f);
                foreach (float s in new[] { -1f, 1f }) { k.Box(Plank, s * 1.15f, 5.1f, 0, 0.1f, 0.7f, 2.4f); k.Box(Plank, 0, 5.1f, s * 1.15f, 2.4f, 0.7f, 0.1f); }
                foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) k.Bar(Wood, x, 5f, z, x, 6.7f, z, 0.08f);
                k.Post(Roof, 0, 6.6f, 0, 1.85f, 0f, 1.4f, 4);
            });
            Add("palisade", 2.2f, k => { for (int i = 0; i < 8; i++) { float h = k.R(2f, 2.7f), x = -1.75f + i * 0.5f; k.Post(Wood, x, 0, 0, 0.27f, 0.25f, h, 5); k.Post(Plank, x, h, 0, 0.25f, 0f, 0.5f, 5); } k.Bar(Plank, -1.9f, 1.4f, 0.27f, 1.9f, 1.5f, 0.27f, 0.09f); });
            Add("roundhouse", 2.9f, k =>
            {
                k.Post(Stone, 0, 0, 0, 2f, 1.9f, 1.5f, 8); k.Post(Roof, 0, 1.3f, 0, 2.7f, 1.2f, 1.6f, 8); k.Post(Roof, 0, 2.9f, 0, 1.2f, 0f, 1.5f, 8);
                k.Box(Dark, 0, 0, 1.9f, 1f, 1.4f, 0.3f); k.Bar(Wood, -0.6f, 0, 2.05f, -0.6f, 1.6f, 2.05f, 0.12f); k.Bar(Wood, 0.6f, 0, 2.05f, 0.6f, 1.6f, 2.05f, 0.12f);
            });
            Add("chalet", 3.2f, k =>
            {
                k.Box(Stone, 0, 0, 0, 3.6f, 1.1f, 3f, 0.98f); k.Box(Plank, 0, 1.1f, 0, 3.6f, 1.6f, 3f);
                Timbers(k, 1.1f, 3.6f, 1.6f, 3f, 0);
                k.Gable(Roof, Plank, 0, 2.7f, 0, 3.6f, 1.6f, 3.2f, 0.45f); k.Gable(Pale, Pale, 0, 2.95f, 0, 3.4f, 1.55f, 3.1f, 0.3f);
                Door(k, 0.9f, 1.5f, 1.3f); Window(k, -0.8f, 1.6f, 1.52f); Window(k, 0.6f, 1.6f, 1.52f);
                k.Box(Stone, 1f, 2.8f, -0.8f, 0.6f, 2f, 0.6f, 0.9f, 0, 0, Dark);
            });
            Add("stall", 1.9f, k =>
            {
                k.Box(Plank, 0, 0, 0.3f, 2.6f, 0.95f, 0.8f);
                foreach (float x in new[] { -1.25f, 1.25f }) { k.Bar(Wood, x, 0, 0.8f, x, 2.1f, 0.8f, 0.07f); k.Bar(Wood, x, 0, -0.8f, x, 2.6f, -0.8f, 0.07f); }
                for (int i = 0; i < 5; i++) { float x = -1.4f + i * 0.56f; k.Sheet(i % 2 == 0 ? Accent : Pale, V(x, 2.65f, -0.95f), V(x + 0.56f, 2.65f, -0.95f), V(x + 0.56f, 2f, 1.05f), V(x, 2f, 1.05f)); }
                for (int i = 0; i < 5; i++) k.Blob(i % 2 == 0 ? Bloom : Leaf, -1f + i * 0.5f, 1.08f, 0.3f, 0.2f, 0.17f, 0.2f, 5);
                k.Post(Glow, 0, 1.75f, 0.7f, 0.1f, 0.14f, 0.25f, 5);
            });
            Add("well", 1.3f, k =>
            {
                Around(8, 0, a => k.At(Mathf.Cos(a) * 0.85f, 0, Mathf.Sin(a) * 0.85f, 90 - a * Mathf.Rad2Deg, 1, () => k.Box(Stone, 0, 0, 0, 0.72f, k.R(0.75f, 0.9f), 0.3f)));
                k.Plate(Water, 0, 0.5f, 0, 0.75f, 8);
                k.Bar(Wood, -0.9f, 0, 0, -0.9f, 2.1f, 0, 0.09f); k.Bar(Wood, 0.9f, 0, 0, 0.9f, 2.1f, 0, 0.09f); k.Bar(Plank, -0.9f, 1.7f, 0, 0.9f, 1.7f, 0, 0.1f, -1, 6);
                k.Post(Roof, 0, 2.05f, 0, 1.2f, 0f, 0.8f, 4);
            });
            Add("cart", 2f, k =>
            {
                k.Box(Plank, 0, 0.75f, 0, 1.3f, 0.6f, 2f, 1.12f, 0, 0, Dark); k.Blob(Bloom, 0, 1.35f, 0, 0.6f, 0.3f, 0.9f);
                foreach (float x in new[] { -0.8f, 0.8f }) { k.Bar(Wood, x - 0.07f, 0.6f, -0.2f, x + 0.07f, 0.6f, -0.2f, 0.6f, -1, 8); k.Bar(Metal, x - 0.12f, 0.6f, -0.2f, x + 0.12f, 0.6f, -0.2f, 0.14f, -1, 5); }
                k.Bar(Wood, -0.5f, 0.8f, 0.9f, -0.4f, 0.1f, 1.9f, 0.06f); k.Bar(Wood, 0.5f, 0.8f, 0.9f, 0.4f, 0.1f, 1.9f, 0.06f);
            });
            Add("barrels", 1.2f, k => { Barrel(k, -0.45f, 0, 0); Barrel(k, 0.5f, 0, 0.15f); Barrel(k, 0, 0, -0.65f); });
            Add("crates", 1.3f, k =>
            {
                k.Box(Plank, -0.4f, 0, 0, 0.95f, 0.9f, 0.95f); k.Box(Wood, 0.62f, 0, 0.1f, 0.75f, 0.7f, 0.75f);
                k.At(-0.3f, 0.9f, 0, 22, 1, () => k.Box(Plank, 0, 0, 0, 0.7f, 0.65f, 0.7f));
                k.Bar(Wood, -0.85f, 0.02f, 0.5f, 0.05f, 0.88f, 0.5f, 0.05f);
            });
            Add("haystack", 1.7f, k => { k.Post(Bloom, 0, 0, 0, 1.3f, 1.5f, 1.1f, 8); k.Post(Bloom, 0, 1.1f, 0, 1.55f, 0.15f, 1.5f, 8); k.Bar(Wood, 0, 2.3f, 0, 0.05f, 3f, 0, 0.06f); });
            Add("fence", 1.7f, k => { for (int i = 0; i < 3; i++) k.Post(Wood, -1.4f + i * 1.4f, 0, 0, 0.11f, 0.09f, k.R(0.95f, 1.15f), 5, k.R(-0.08f, 0.08f)); k.Bar(Plank, -1.55f, 0.45f, 0.08f, 1.5f, 0.4f, 0.08f, 0.06f); k.Bar(Plank, -1.5f, 0.85f, 0.08f, 1.55f, 0.8f, 0.08f, 0.06f); });
            Add("crops", 1.8f, k => { for (int r = 0; r < 3; r++) { k.Box(Soil, 0, 0, -1f + r, 2.4f, 0.14f, 0.45f, 0.8f); for (int i = 0; i < 4; i++) k.Spike(i % 2 == 0 ? Bloom : Leaf, -0.9f + i * 0.6f, 0.1f, -1f + r, 0.17f, k.R(0.5f, 0.9f)); } });
            Add("signpost", 0.9f, k => { k.Post(Wood, 0, 0, 0, 0.1f, 0.08f, 2f, 5, 0.1f); k.At(0.08f, 1.4f, 0.1f, 14, 1, () => k.Box(Plank, 0.2f, 0, 0, 0.95f, 0.26f, 0.08f)); k.At(0.05f, 1.05f, 0.1f, -20, 1, () => k.Box(Plank, -0.2f, 0, 0, 0.9f, 0.24f, 0.08f)); });
            Add("lantern", 0.7f, k =>
            {
                k.Post(Wood, 0, 0, 0, 0.1f, 0.08f, 2.3f, 5); k.Bar(Wood, 0, 2.2f, 0, 0.45f, 2.3f, 0, 0.05f);
                k.Post(Metal, 0.42f, 2.1f, 0, 0.17f, 0f, 0.18f, 5); k.Post(Glow, 0.42f, 1.8f, 0, 0.11f, 0.14f, 0.3f, 5);
            });
            Add("pennant", 1.2f, k => { k.Post(Wood, 0, 0, 0, 0.1f, 0.06f, 4f, 5); k.Sheet(Accent, V(0, 3.9f, 0), V(1.1f, 3.5f, 0.15f), V(1.1f, 3.45f, 0.15f), V(0, 3f, 0)); k.Sheet(Bloom, V(0, 3f, 0), V(0.7f, 2.75f, -0.1f), V(0.7f, 2.7f, -0.1f), V(0, 2.5f, 0)); });
            Add("skeps", 1.1f, k => { k.Box(Plank, 0, 0.45f, 0, 1.8f, 0.1f, 0.7f); foreach (float x in new[] { -0.7f, 0.7f }) k.Box(Wood, x, 0, 0, 0.12f, 0.45f, 0.5f); for (int i = -1; i <= 1; i++) { k.Post(Bloom, i * 0.58f, 0.55f, 0, 0.27f, 0.22f, 0.25f, 6); k.Post(Bloom, i * 0.58f, 0.8f, 0, 0.22f, 0.05f, 0.25f, 6); } });
            Add("quarryhoist", 3.4f, k =>
            {
                k.Bar(Wood, -1.2f, 0, -1f, 0, 4.6f, 0, 0.2f, 0.14f, 5); k.Bar(Wood, -1.2f, 0, 1f, 0, 4.6f, 0, 0.2f, 0.14f, 5); k.Bar(Wood, 1.2f, 0, 0, 0, 4.6f, 0, 0.18f, 0.14f, 5);
                k.Bar(Plank, -1.4f, 3.9f, 0, 3f, 5f, 0, 0.17f, 0.13f); k.Bar(Dark, 2.8f, 4.9f, 0, 2.8f, 2.2f, 0, 0.04f); k.Box(Stone, 2.75f, 1.4f, 0, 0.9f, 0.8f, 0.8f);
                k.Bar(Wood, -1.5f, 1f, -0.4f, -1.5f, 1f, 0.4f, 0.4f, -1, 6);
            });
            Add("cutstone", 1.7f, k => { k.Box(Stone, -0.6f, 0, 0, 1.2f, 0.8f, 1f); k.Box(Stone, 0.7f, 0, 0.1f, 1.1f, 0.75f, 1f); k.At(0, 0.8f, 0, 8, 1, () => k.Box(Stone, 0, 0, 0, 1.2f, 0.75f, 0.9f)); k.Post(Stone, 1.2f, 0, -0.75f, 0.24f, 0f, 0.35f, 4); });
            Add("scaffold", 2.1f, k =>
            {
                for (int i = 0; i < 3; i++) { foreach (float z in new[] { -0.6f, 0.6f }) k.Bar(Wood, -1.6f + i * 1.6f, 0, z, -1.6f + i * 1.6f, 4.2f, z, 0.08f); }
                for (int j = 0; j < 2; j++) { k.Box(Plank, 0, 1.7f + j * 1.8f, 0, 3.6f, 0.12f, 1.3f); k.Bar(Wood, -1.6f, j * 1.8f, 0.65f, 1.6f, 1.7f + j * 1.8f, 0.65f, 0.05f); }
            });
            Add("boat", 2.3f, k =>
            {
                Vector3 n = V(0, 0.8f, 2.2f), t = V(0, 0.7f, -1.7f), kn = V(0, 0.1f, 1.6f), kt = V(0, 0.05f, -1.5f), mid = V(0, 0.7f, 0);
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 w = V(s * 0.85f, 0.65f, 0.3f), q = V(s * 0.7f, 0.65f, -1.6f);
                    k.Sheet(Accent, n, w, kn, kn); k.Sheet(Plank, w, q, kt, kn); k.Sheet(Plank, q, t, kt, kt); k.Bar(Wood, n, w, 0.06f); k.Bar(Wood, w, q, 0.06f);
                }
                k.Box(Wood, 0, 0.45f, -0.3f, 1.4f, 0.08f, 0.35f); k.Bar(Wood, 0, 0.3f, 0.5f, 0.1f, 3.2f, 0.5f, 0.07f, 0.05f); k.Sheet(Pale, V(0.1f, 3f, 0.5f), V(0.1f, 0.9f, 0.5f), V(0.2f, 0.9f, -1.2f), V(0.1f, 3f, 0.5f));
            });
            Add("pilings", 1.5f, k => { for (int i = 0; i < 5; i++) k.Post(Wood, Mathf.Cos(i * 1.3f) * 1f, -1f, Mathf.Sin(i * 1.3f) * 1f, 0.22f, 0.18f, k.R(1.8f, 3f), 6, 0.05f, 0, Plank); k.Hoop(Pale, 0.31f, 1f, 0.95f, 0.28f, 0.05f, 6); });
            Add("parasol", 1.7f, k => { k.Post(Wood, 0, 0, 0, 0.07f, 0.05f, 2.2f, 5, 0.2f); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4, b = a + Mathf.PI / 4; k.Sheet(i % 2 == 0 ? Accent : Pale, V(0.2f, 2.5f, 0), V(0.2f + Mathf.Cos(a) * 1.4f, 1.95f, Mathf.Sin(a) * 1.4f), V(0.2f + Mathf.Cos(b) * 1.4f, 1.95f, Mathf.Sin(b) * 1.4f), V(0.2f, 2.5f, 0)); } k.Box(Bloom, 0.9f, 0, 0.6f, 0.6f, 0.05f, 1.2f); });
            Add("beachhut", 2.1f, k => { k.Box(Wood, 0, 0, 0, 2.2f, 0.3f, 2.2f); for (int i = 0; i < 4; i++) k.Box(i % 2 == 0 ? Accent : Pale, -0.75f + i * 0.5f, 0.3f, 0, 0.5f, 1.8f, 2f); k.Gable(Roof, Pale, 0, 2.1f, 0, 2f, 0.9f, 2f, 0.25f); k.Box(Plank, 0, 0.3f, 1.02f, 0.7f, 1.4f, 0.08f); });
            Add("ferriswheel", 3.5f, k =>
            {
                foreach (float z in new[] { -0.6f, 0.6f }) { k.Bar(Metal, -1.8f, 0, z, 0, 4.2f, z, 0.14f); k.Bar(Metal, 1.8f, 0, z, 0, 4.2f, z, 0.14f); }
                k.Moving(MotionKind.Spin, V(0, 4.2f, 0), 8f, 0, m =>
                {
                    m.Hoop(Accent, 0, 0, 0.4f, 3.1f, 0.09f, 8); m.Hoop(Accent, 0, 0, -0.4f, 3.1f, 0.09f, 8);
                    Around(8, 0, a => { m.Bar(Pale, 0, 0, 0, Mathf.Cos(a) * 3.1f, Mathf.Sin(a) * 3.1f, 0, 0.05f); m.Box(a < 3 ? Bloom : Glow, Mathf.Cos(a) * 3.1f, Mathf.Sin(a) * 3.1f - 0.3f, 0, 0.6f, 0.6f, 0.6f, 0.8f); });
                });
            });
        }

        static void Barrel(PropBuilder k, float x, float y, float z)
        {
            k.Post(Plank, x, y, z, 0.32f, 0.41f, 0.45f, 7); k.Post(Plank, x, y + 0.45f, z, 0.41f, 0.32f, 0.45f, 7, 0, 0, Wood); k.Post(Metal, x, y + 0.38f, z, 0.43f, 0.43f, 0.12f, 7);
        }

        static void AddRuins()
        {
            Add("column", 1.2f, k => { k.Box(Stone, 0, 0, 0, 1.4f, 0.35f, 1.4f); float y = 0.35f; int n = k.Rng.Next(2, 5); for (int i = 0; i < n; i++) { k.Post(Stone, k.R(-0.05f, 0.05f), y, 0, 0.5f, 0.47f, 1f, 8); y += 1f; } if (n > 3) k.Box(Stone, 0, y, 0, 1.3f, 0.35f, 1.3f, 1.05f); else k.Post(Soil, 0.1f, y, 0, 0.45f, 0.15f, 0.35f, 6, 0.1f); });
            Add("brokenwall", 2.2f, k => { for (int i = 0; i < 5; i++) { int h = 1 + (i * 7 + k.Rng.Next(3)) % 4; for (int j = 0; j < h; j++) k.Box(Stone, -1.6f + i * 0.8f + (j % 2) * 0.1f, j * 0.55f, k.R(-0.05f, 0.05f), 0.76f, 0.52f, 0.7f); } });
            Add("ruinarch", 2.2f, k =>
            {
                foreach (float x in new[] { -1.5f, 1.5f }) for (int j = 0; j < 4; j++) k.Box(Stone, x + k.R(-0.05f, 0.05f), j * 0.65f, 0, 0.8f, 0.62f, 0.9f);
                k.Hoop(Stone, 0, 2.6f, 0, 1.5f, 0.45f, 6, 0, 180); k.Blob(Leaf, 1.4f, 3.7f, 0, 0.5f, 0.35f, 0.5f, 5);
            });
            Add("obelisk", 1.2f, k => { k.Box(Stone, 0, 0, 0, 1.5f, 0.5f, 1.5f, 0.9f); float l = k.R(-0.3f, 0.3f); k.Box(Stone, 0, 0.5f, 0, 0.95f, 3.6f, 0.95f, 0.6f, l); k.Post(Accent, l, 4.1f, 0, 0.4f, 0f, 0.5f, 4); k.Box(Glow, l * 0.3f, 1.6f, 0.42f, 0.35f, 0.35f, 0.1f); });
            Add("steppedshrine", 3f, k => { for (int i = 0; i < 4; i++) k.Box(i % 2 == 0 ? Stone : Soil, 0, i * 0.65f, 0, 4f - i * 0.8f, 0.65f, 4f - i * 0.8f, 0.95f); foreach (float x in new[] { -0.5f, 0.5f }) k.Box(Stone, x, 2.6f, 0.4f, 0.3f, 1.1f, 0.3f); k.Box(Stone, 0, 2.6f, -0.3f, 1.3f, 1.1f, 0.4f); k.Box(Accent, 0, 3.7f, 0, 1.6f, 0.3f, 1.5f, 0.8f); });
            Add("urns", 1f, k => { for (int i = 0; i < 3; i++) { float x = Mathf.Cos(i * 2.1f) * 0.5f, z = Mathf.Sin(i * 2.1f) * 0.5f, s = k.R(0.7f, 1.1f); k.At(x, 0, z, 0, s, () => { k.Post(Accent, 0, 0, 0, 0.18f, 0.38f, 0.5f, 7); k.Post(Accent, 0, 0.5f, 0, 0.38f, 0.16f, 0.3f, 7); k.Post(Pale, 0, 0.8f, 0, 0.16f, 0.25f, 0.14f, 7, 0, 0, Dark); }); } });
            Add("gravestone", 0.8f, k => { float l = k.R(-0.15f, 0.15f); k.Box(Soil, 0, 0, 0.1f, 0.95f, 0.15f, 0.9f, 0.85f); k.Box(Stone, 0, 0.1f, -0.2f, 0.75f, 0.9f, 0.22f, 1f, l); k.Box(Stone, l, 1f, -0.2f, 0.75f, 0.25f, 0.22f, 0.5f); });
            Add("crypt", 2.4f, k => { k.Box(Stone, 0, 0, 0, 3.2f, 0.35f, 3.2f); k.Box(Stone, 0, 0.35f, 0, 2.6f, 1.9f, 2.6f, 0.95f); k.Box(Dark, 0, 0.35f, 1.27f, 0.9f, 1.4f, 0.12f); foreach (float x in new[] { -1.05f, 1.05f }) k.Post(Stone, x, 0.35f, 1.35f, 0.2f, 0.17f, 1.9f, 6); k.Gable(Roof, Stone, 0, 2.3f, 0, 2.7f, 1f, 2.8f, 0.2f); k.Post(Glow, 0.7f, 0.4f, 1.5f, 0.1f, 0.05f, 0.25f, 5); });
            Add("ironfence", 1.6f, k => { for (int i = 0; i < 7; i++) { float x = -1.35f + i * 0.45f; k.Post(Metal, x, 0, 0, 0.05f, 0.05f, 1.3f, 4); k.Spike(Metal, x, 1.3f, 0, 0.1f, 0.25f); } k.Bar(Metal, -1.45f, 0.3f, 0, 1.45f, 0.3f, 0, 0.045f); k.Bar(Metal, -1.45f, 1.1f, 0, 1.45f, 1.1f, 0, 0.045f); });
            Add("standingstones", 2.3f, k => Around(6, k.R(0, 1), a => k.At(Mathf.Cos(a) * 1.65f, 0, Mathf.Sin(a) * 1.65f, 90 - a * Mathf.Rad2Deg, 1, () => k.Box(Stone, 0, 0, 0, 0.7f, k.R(1.2f, 2.5f), 0.4f, 0.75f, k.R(-0.15f, 0.15f)))));
            Add("webframe", 1.8f, k =>
            {
                k.Post(Wood, -1.5f, 0, 0, 0.2f, 0.08f, 4f, 5, 0.3f); k.Post(Wood, 1.5f, 0, 0, 0.2f, 0.08f, 3.6f, 5, -0.2f);
                for (int r = 1; r < 4; r++) k.Hoop(Pale, 0, 2f, 0, r * 0.4f, 0.025f, 8);
                Around(8, 0, a => k.Bar(Pale, 0, 2f, 0, Mathf.Cos(a) * 1.35f, 2f + Mathf.Sin(a) * 1.6f, 0, 0.02f, -1, 3));
            });
            Add("cocoon", 0.7f, k => { k.Post(Stone, 0, 5.8f, 0, 0.1f, 0.65f, 0.9f, 6); k.Moving(MotionKind.Sway, V(0, 6f, 0), 0.8f, 5f, m => { m.Bar(Pale, 0, 0, 0, 0, -2f, 0, 0.04f, -1, 3); m.Post(Pale, 0, -3.6f, 0, 0.15f, 0.6f, 0.9f, 7); m.Post(Pale, 0, -2.7f, 0, 0.6f, 0.05f, 0.8f, 7); m.Post(Glow, 0, -3f, 0, 0.61f, 0.61f, 0.12f, 7); }); }, true);
            Add("silkbridge", 2.1f, k => { for (int i = 0; i < 6; i++) { float a = i * 0.9f; k.Bar(Pale, Mathf.Cos(a) * 1.8f, 0, Mathf.Sin(a) * 1.8f, -Mathf.Cos(a) * 0.3f, k.R(1.8f, 3f), -Mathf.Sin(a) * 0.3f, 0.04f, 0.03f, 3); } k.Blob(Pale, 0, 0.4f, 0, 0.9f, 0.5f, 0.8f); });
        }

        static void Cog(PropBuilder k, Swatch s, float r, float thick)
        {
            k.Bar(s, 0, 0, -thick, 0, 0, thick, r, -1, 8); k.Bar(Dark, 0, 0, -thick - 0.05f, 0, 0, thick + 0.05f, r * 0.3f, -1, 6);
            Around(8, 0.2f, a => k.Bar(s, Mathf.Cos(a) * r * 0.85f, Mathf.Sin(a) * r * 0.85f, 0, Mathf.Cos(a) * r * 1.22f, Mathf.Sin(a) * r * 1.22f, 0, thick * 1.1f, thick * 0.8f));
        }

        static void AddIndustry()
        {
            Add("cogwheel", 2f, k => { k.Box(Stone, 0, 0, 0, 1.2f, 0.9f, 1f, 0.8f); k.Moving(MotionKind.Spin, V(0, 2f, 0), k.Chance(0.5f) ? 25f : -25f, 0, m => Cog(m, Metal, 1.4f, 0.2f)); });
            Add("coghalf", 2.6f, k => { k.At(0, 0.4f, 0, 0, 1, () => Cog(k, Metal, 2f, 0.25f)); });
            Add("clockface", 1.5f, k => { k.Box(Stone, 0, 0, 0, 2.4f, 3f, 1.2f, 0.9f); k.Bar(Pale, 0, 3.7f, -0.3f, 0, 3.7f, 0.4f, 1.4f, -1, 8); k.Bar(Metal, 0, 3.7f, 0.5f, 0.1f, 4.7f, 0.5f, 0.09f, 0.03f); k.Bar(Accent, 0, 3.7f, 0.5f, 0.7f, 3.4f, 0.5f, 0.09f, 0.03f); });
            Add("pipes", 1.8f, k => { for (int i = 0; i < 3; i++) { float x = -0.9f + i * 0.9f, h = 1.6f + i * 0.7f; k.Post(Metal, x, 0, 0, 0.24f, 0.24f, h, 6); k.Bar(Metal, x, h, 0, x + 0.6f, h + 0.1f, 0.2f, 0.24f, -1, 6); k.Post(Accent, x, h * 0.5f, 0, 0.32f, 0.32f, 0.16f, 6); } });
            Add("furnace", 2f, k => { k.Box(Stone, 0, 0, 0, 2.6f, 2.2f, 2.2f, 0.85f); k.Box(Dark, 0, 0.3f, 1.02f, 1.3f, 1.1f, 0.2f); k.Box(Glow, 0, 0.4f, 1.1f, 1f, 0.8f, 0.12f); k.Post(Stone, 0, 2.1f, -0.2f, 0.7f, 0.5f, 2.4f, 6, 0.1f, 0, Glow); k.Bar(Metal, -1.3f, 1.8f, 1f, 1.3f, 1.8f, 1f, 0.08f); });
            Add("anvil", 0.9f, k => { k.Post(Wood, 0, 0, 0, 0.45f, 0.4f, 0.6f, 6); k.Box(Metal, 0, 0.6f, 0, 0.45f, 0.25f, 0.35f, 1.2f); k.Box(Metal, 0, 0.85f, 0, 1f, 0.25f, 0.45f); k.Bar(Metal, 0.5f, 0.98f, 0, 0.85f, 1.02f, 0, 0.14f, 0.02f); });
            Add("minecart", 1.5f, k => { foreach (float x in new[] { -0.45f, 0.45f }) k.Bar(Metal, x, 0.1f, -1.3f, x, 0.1f, 1.3f, 0.06f); for (int i = 0; i < 4; i++) k.Box(Wood, 0, 0, -1.1f + i * 0.72f, 1.4f, 0.08f, 0.22f); foreach (float z in new[] { -0.4f, 0.4f }) k.Bar(Metal, -0.55f, 0.35f, z, 0.55f, 0.35f, z, 0.24f, -1, 6); k.Box(Metal, 0, 0.45f, 0, 0.95f, 0.75f, 1.3f, 1.2f, 0, 0, Dark); for (int i = 0; i < 3; i++) k.Post(Glow, -0.2f + i * 0.2f, 1.1f, -0.3f + i * 0.3f, 0.26f, 0f, 0.4f, 5); });
            Add("mineprop", 2f, k => { foreach (float x in new[] { -1.5f, 1.5f }) k.Bar(Wood, x, 0, 0, x * 0.85f, 2.8f, 0, 0.2f, 0.17f, 5); k.Bar(Plank, -1.8f, 2.9f, 0, 1.8f, 2.8f, 0, 0.2f, -1, 5); k.Bar(Wood, -1.35f, 1.9f, 0, -0.6f, 2.8f, 0, 0.09f); k.Bar(Wood, 1.35f, 1.9f, 0, 0.6f, 2.8f, 0, 0.09f); k.Post(Glow, 0.3f, 2.1f, 0, 0.12f, 0.16f, 0.35f, 5); });
            Add("chainpost", 1.6f, k => { foreach (float x in new[] { -1.3f, 1.3f }) k.Post(Metal, x, 0, 0, 0.2f, 0.14f, 1.8f, 6); for (int i = 0; i < 6; i++) { float x = -1.2f + i * 0.4f, y = 1.6f - Mathf.Sin((i + 0.5f) / 6 * Mathf.PI) * 0.7f; k.Box(Metal, x + 0.2f, y, 0, 0.3f, i % 2 == 0 ? 0.2f : 0.1f, i % 2 == 0 ? 0.1f : 0.2f); } });
            Add("stack", 1.1f, k => { float h = k.R(4.5f, 7f); k.Post(Stone, 0, 0, 0, 1f, 0.6f, h, 7, 0.2f); k.Post(Accent, 0.2f, h, 0, 0.72f, 0.72f, 0.3f, 7, 0, 0, Glow); k.Post(Stone, 0.1f, h * 0.5f, 0, 0.9f, 0.88f, 0.25f, 7); });
            Add("skyrod", 1.2f, k => { k.Box(Stone, 0, 0, 0, 1.4f, 0.6f, 1.4f, 0.8f); k.Post(Metal, 0, 0.6f, 0, 0.18f, 0.07f, 6f, 5); for (int i = 0; i < 4; i++) k.Post(i % 2 == 0 ? Accent : Metal, 0, 2.2f + i, 0, 0.55f - i * 0.09f, 0.55f - i * 0.09f, 0.14f, 7); k.Blob(Glow, 0, 6.7f, 0, 0.3f, 0.3f, 0.3f, 5); });
            Add("saltpan", 2.2f, k => { k.Box(Pale, 0, 0, 0, 3.4f, 0.3f, 2.4f, 0.97f); k.Box(Water, 0, 0.3f, 0, 3f, 0.04f, 2f); k.Bar(Wood, 1.2f, 0.3f, 0.8f, -0.6f, 1.6f, -0.3f, 0.05f); k.Post(Pale, -0.8f, 0.3f, 0.3f, 0.45f, 0f, 0.5f, 6); });
            Add("container", 2.3f, k => { k.Box(Accent, 0, 0, 0, 1.7f, 1.5f, 3.8f); k.At(0.1f, 1.5f, 0, k.R(-8, 8), 1, () => { if (k.Chance(0.6f)) k.Box(Roof, 0, 0, 0, 1.7f, 1.5f, 3.6f); }); for (int i = 0; i < 6; i++) k.Box(Dark, 0.86f, 0.1f, -1.6f + i * 0.62f, 0.06f, 1.3f, 0.1f); });
            Add("dockcrane", 3.7f, k => { foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) k.Bar(Metal, x * 1.4f, 0, z * 1.2f, x * 0.8f, 5f, z * 0.8f, 0.16f); k.Box(Accent, 0, 5f, 0, 2f, 1.4f, 1.9f); k.Box(Glow, 0, 5.4f, 0.96f, 1.2f, 0.6f, 0.08f); k.Bar(Accent, 0, 6.2f, 0, 0, 8.4f, 3.5f, 0.2f, 0.12f); k.Bar(Dark, 0, 8.3f, 3.3f, 0, 4.6f, 3.3f, 0.04f); k.Bar(Metal, 0, 6.4f, 0, 0, 7.4f, -1.4f, 0.14f); });
        }

        static void AddCity()
        {
            Add("townblock", 3f, k =>
            {
                float h = k.R(4f, 7.5f), y = 0; int n = Mathf.CeilToInt(h / 2.2f);
                k.Box(Stone, 0, 0, 0, 3.8f, 0.4f, 3.6f);
                for (int i = 0; i < n; i++, y += 2.2f) { k.Box(i % 2 == 0 ? Pale : Plank, 0, y, 0, 3.4f, 2.1f, 3.2f); k.Box(Stone, 0, y + 2.1f, 0, 3.6f, 0.12f, 3.4f); for (int j = -1; j <= 1; j++) { k.Box(k.Chance(0.6f) ? Glow : Dark, j, y + 0.7f, 1.62f, 0.55f, 0.9f, 0.08f); k.Box(Dark, j, y + 0.7f, -1.62f, 0.55f, 0.9f, 0.08f); } }
                k.Box(Roof, 0, y, 0, 3.6f, 1f, 3.4f, 0.65f); k.Box(Stone, 1f, y + 0.4f, -0.6f, 0.5f, 1.4f, 0.5f);
            });
            Add("chimneys", 1.4f, k => { k.Box(Stone, 0, 0, 0, 2.2f, 1.3f, 0.9f, 0.95f); for (int i = 0; i < 4; i++) { float x = -0.75f + i * 0.5f; k.Post(Roof, x, 1.3f, 0, 0.19f, 0.15f, k.R(0.5f, 0.9f), 6, 0, 0, Dark); } });
            Add("watertank", 1.6f, k => { foreach (float x in new[] { -0.8f, 0.8f }) foreach (float z in new[] { -0.8f, 0.8f }) k.Bar(Metal, x, 0, z, x * 0.85f, 2f, z * 0.85f, 0.09f); k.Post(Plank, 0, 2f, 0, 1.3f, 1.2f, 1.9f, 8); k.Post(Metal, 0, 2.7f, 0, 1.31f, 1.3f, 0.12f, 8); k.Post(Roof, 0, 3.9f, 0, 1.4f, 0f, 0.8f, 8); });
            Add("streetlamp", 0.9f, k => { k.Post(Metal, 0, 0, 0, 0.2f, 0.07f, 3.4f, 6); k.Bar(Metal, 0, 3.3f, 0, 0.7f, 3.5f, 0, 0.05f); k.Post(Glow, 0.68f, 3.05f, 0, 0.2f, 0.12f, 0.38f, 6); });
            Add("rooftopgarden", 1.7f, k => { k.Box(Wood, 0, 0, 0, 2.6f, 0.5f, 1.3f, 1f, 0, 0, Soil); for (int i = 0; i < 4; i++) k.Blob(i % 2 == 0 ? Leaf : Bloom, -0.9f + i * 0.6f, 0.75f, 0, 0.4f, 0.4f, 0.4f, 5); });
            Add("washing", 2f, k => { foreach (float x in new[] { -1.8f, 1.8f }) k.Post(Wood, x, 0, 0, 0.09f, 0.07f, 2.2f, 5); k.Bar(Pale, -1.8f, 2.1f, 0, 1.8f, 2.1f, 0, 0.02f, -1, 3); for (int i = 0; i < 4; i++) { float x = -1.4f + i * 0.75f; k.Sheet(i % 2 == 0 ? Accent : Pale, V(x, 2.1f, 0), V(x + 0.55f, 2.1f, 0), V(x + 0.52f, k.R(1f, 1.4f), 0.12f), V(x + 0.03f, 1.1f, 0.12f)); } });
            Add("umbrellas", 1.8f, k => { for (int i = 0; i < 3; i++) { float x = Mathf.Cos(i * 2.1f) * 0.75f, z = Mathf.Sin(i * 2.1f) * 0.75f, y = 1.8f + i * 0.45f; k.Post(Wood, x, 0, z, 0.05f, 0.05f, y, 4); k.Post(i == 0 ? Accent : i == 1 ? Bloom : Roof, x, y - 0.2f, z, 0.95f, 0f, 0.5f, 7); } });
            Add("lanternstring", 2.2f, k => { foreach (float x in new[] { -2f, 2f }) k.Post(Wood, x, 0, 0, 0.1f, 0.07f, 3.3f, 5); for (int i = 0; i < 6; i++) { float a = i / 6f, b = (i + 1) / 6f; float ya = 3.2f - Mathf.Sin(a * Mathf.PI) * 0.7f, yb = 3.2f - Mathf.Sin(b * Mathf.PI) * 0.7f; k.Bar(Dark, -2 + a * 4, ya, 0, -2 + b * 4, yb, 0, 0.02f, -1, 3); if (i > 0) { k.Post(Glow, -2 + a * 4, ya - 0.45f, 0, 0.12f, 0.2f, 0.2f, 6); k.Post(Glow, -2 + a * 4, ya - 0.25f, 0, 0.2f, 0.1f, 0.2f, 6); } } });
            Add("signboard", 1.2f, k => { k.Post(Metal, 0, 0, 0, 0.12f, 0.1f, 4.2f, 5); for (int i = 0; i < 3; i++) { k.Box(Dark, 0.55f, 1.7f + i * 0.85f, 0, 0.95f, 0.75f, 0.16f); k.Box(Glow, 0.55f, 1.82f + i * 0.85f, 0.03f, 0.7f, 0.5f, 0.18f); } });
            Add("glasstower", 3.3f, k =>
            {
                float h = k.R(9f, 17f), y = 0, w = 4.2f; float turn = 0;
                for (int i = 0; i < 4; i++) { float part = h / 4; k.At(0, y, 0, turn, 1, () => { k.Box(Water, 0, 0, 0, w, part, w, 0.92f); k.Box(Glow, 0, part - 0.16f, 0, w * 0.95f, 0.16f, w * 0.95f); for (int j = 1; j < 4; j++) k.Box(Metal, 0, part * j / 4, 0, w * (1.02f - j * 0.02f), 0.09f, w * (1.02f - j * 0.02f)); }); y += part; w *= 0.88f; turn += 11; }
                k.Post(Metal, 0, y, 0, 0.14f, 0.03f, 2.6f, 5);
            });
            Add("holosign", 1.6f, k =>
            {
                k.Post(Metal, 0, 0, 0, 0.6f, 0.4f, 0.5f, 6, 0, 0, Glow);
                k.Moving(MotionKind.Bob, V(0, 3f, 0), 1.1f, 0.15f, m =>
                {
                    m.Hoop(Glow, 0, 0, 0, 1.4f, 0.06f, 8); m.Sheet(Bloom, V(-1f, -0.5f, 0), V(1f, -0.5f, 0), V(1f, -0.25f, 0), V(-1f, -0.25f, 0));
                    m.Sheet(Accent, V(-0.7f, 0, 0), V(0.7f, 0, 0), V(0.45f, 0.65f, 0), V(-0.45f, 0.65f, 0));
                });
            });
            Add("podgarden", 1.7f, k => { k.Post(Metal, 0, 0, 0, 0.4f, 1.4f, 0.8f, 8, 0, 0, Glow); k.Post(Soil, 0, 0.8f, 0, 1.25f, 1.2f, 0.12f, 8); k.Blob(Leaf, 0, 1.5f, 0, 0.9f, 0.75f, 0.9f); });
            Add("mast", 1.5f, k => { foreach (float a in new[] { 0f, 2.1f, 4.2f }) k.Bar(Metal, Mathf.Cos(a) * 1.2f, 0, Mathf.Sin(a) * 1.2f, 0, 6f, 0, 0.09f, 0.05f); for (int i = 1; i < 4; i++) k.Post(Accent, 0, i * 1.4f, 0, 1f - i * 0.2f, 1f - i * 0.2f, 0.1f, 3); k.Post(Metal, 0, 5.8f, 0, 0.08f, 0.02f, 1.8f, 4); k.Blob(Glow, 0, 6f, 0, 0.2f, 0.2f, 0.2f, 5); });
            Add("traffic", 1.7f, k => k.Moving(MotionKind.Traffic, V(0, 0, 0), 14f, 0, m =>
            {
                m.Box(Accent, 0, 0.2f, 0, 1.2f, 0.45f, 2.6f, 0.85f); m.Box(Water, 0, 0.62f, -0.1f, 0.95f, 0.45f, 1.4f, 0.7f); m.Box(Glow, 0, 0.3f, 1.25f, 0.9f, 0.14f, 0.12f); m.Box(Bloom, 0, 0.3f, -1.28f, 0.9f, 0.12f, 0.12f); foreach (float x in new[] { -0.55f, 0.55f }) m.Box(Glow, x, 0.08f, 0, 0.25f, 0.14f, 1.8f);
            }), true);
            Add("skiff", 1.8f, k => k.Moving(MotionKind.Traffic, V(0, 0, 0), 3f, 0, m =>
            {
                m.Box(Plank, 0, -2.2f, 0, 0.9f, 0.6f, 1.4f, 1.15f, 0, 0, Dark); foreach (float x in new[] { -0.45f, 0.45f }) foreach (float z in new[] { -0.6f, 0.6f }) m.Bar(Wood, x, -1.6f, z, x * 1.8f, 0, z * 1.4f, 0.03f, -1, 3);
                m.Post(Accent, 0, -0.4f, 0, 0.7f, 1.7f, 1.2f, 8); m.Post(Pale, 0, 0.8f, 0, 1.7f, 1.4f, 0.7f, 8); m.Post(Accent, 0, 1.5f, 0, 1.4f, 0.2f, 0.7f, 8);
            }), true);
        }
    }
}
