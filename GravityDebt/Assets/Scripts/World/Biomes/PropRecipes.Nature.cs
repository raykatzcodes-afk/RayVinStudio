using UnityEngine;
using static GravityDebt.World.Swatch;

namespace GravityDebt.World
{
    internal static partial class PropRecipes
    {
        static void AddPlants()
        {
            Add("broadleaf", 2.6f, k =>
            {
                float h = k.R(2.4f, 3.4f), lean = k.R(-0.4f, 0.4f);
                k.Post(Wood, 0, 0, 0, 0.45f, 0.26f, h, 6, lean);
                k.Bar(Wood, lean, h * 0.7f, 0, lean + 1f, h + 0.6f, 0.4f, 0.15f, 0.08f);
                k.Blob(Leaf, lean, h + 1.1f, 0, 1.7f, 1.3f, 1.6f);
                k.Blob(Leaf, lean + 1f, h + 0.7f, 0.5f, 1f, 0.8f, 1f, 5);
                k.Blob(Leaf, lean - 0.8f, h + 0.9f, -0.6f, 1.1f, 0.9f, 1f, 5);
            });
            Add("pine", 1.7f, k => Conifer(k, false));
            Add("snowpine", 1.7f, k => Conifer(k, true));
            Add("birch", 1.7f, k =>
            {
                float lean = k.R(-0.3f, 0.3f);
                k.Post(Pale, 0, 0, 0, 0.2f, 0.12f, 4f, 5, lean);
                for (int i = 0; i < 3; i++) k.Box(Dark, lean * (0.3f + i * 0.2f), 0.9f + i * 0.9f, 0.15f, 0.2f, 0.12f, 0.12f);
                k.Blob(Leaf, lean, 4.1f, 0, 1f, 1.5f, 1f, 5);
                k.Blob(Leaf, lean + 0.5f, 3.2f, 0.3f, 0.8f, 0.8f, 0.8f, 5);
            });
            Add("weeper", 2.2f, k =>
            {
                k.Post(Wood, 0, 0, 0, 0.5f, 0.3f, 3f, 6, 0.4f);
                k.Blob(Leaf, 0.4f, 3.7f, 0, 1.7f, 0.9f, 1.7f);
                Around(8, k.R(0, 1), a =>
                {
                    float x = 0.4f + Mathf.Cos(a) * 1.5f, z = Mathf.Sin(a) * 1.5f;
                    k.Post(Leaf, x, k.R(0.6f, 1.6f), z, 0.05f, 0.32f, 2.2f, 4, -Mathf.Cos(a) * 0.3f, -Mathf.Sin(a) * 0.3f);
                });
            });
            Add("palm", 2.9f, k =>
            {
                float x = 0;
                for (int i = 0; i < 4; i++) { k.Post(Wood, x, i * 1.1f, 0, 0.26f - i * 0.03f, 0.2f - i * 0.03f, 1.15f, 5, 0.1f + i * 0.09f); x += 0.1f + i * 0.09f; }
                Around(7, k.R(0, 1), a =>
                {
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    Vector3 root = V(x, 4.4f, 0), mid = V(x + c * 1.1f, 4.8f, s * 1.1f), tip = V(x + c * 1.9f, 3.8f, s * 1.9f), side = V(-s, 0, c) * 0.32f;
                    k.Sheet(Leaf, root, mid - side, mid + side, root);
                    k.Sheet(Leaf, mid - side, tip, tip, mid + side);
                });
                k.Blob(Bloom, x + 0.2f, 4.2f, 0.1f, 0.2f, 0.2f, 0.2f, 5);
            });
            Add("flattop", 3f, k =>
            {
                k.Post(Wood, 0, 0, 0, 0.35f, 0.2f, 2.2f, 5, 0.3f);
                k.Bar(Wood, 0.3f, 2.1f, 0, 1.5f, 3.5f, 0.3f, 0.15f, 0.1f);
                k.Bar(Wood, 0.3f, 2.1f, 0, -1f, 3.8f, -0.4f, 0.16f, 0.1f);
                k.Blob(Leaf, 1.4f, 3.6f, 0.3f, 1.4f, 0.4f, 1.3f);
                k.Blob(Leaf, -1f, 4f, -0.4f, 1.8f, 0.45f, 1.6f, 7);
            });
            Add("deadtree", 1.6f, k =>
            {
                float l = k.R(-0.4f, 0.4f);
                k.Post(Wood, 0, 0, 0, 0.42f, 0.2f, 2.4f, 5, l);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 1.7f + k.R(0, 0.6f), c = Mathf.Cos(a), s = Mathf.Sin(a), y = 1.6f + i * 0.25f;
                    var elbow = V(l * 0.8f + c * 0.8f, y + 0.7f, s * 0.8f);
                    k.Bar(Wood, V(l * 0.8f, y, 0), elbow, 0.13f, 0.08f);
                    k.Bar(Wood, elbow, elbow + V(c * 0.3f, 0.9f, s * 0.3f), 0.08f, 0f, 3);
                }
            });
            Add("cane", 1.5f, k =>
            {
                for (int i = 0; i < 6; i++)
                {
                    float x = k.R(-0.8f, 0.8f), z = k.R(-0.8f, 0.8f), h = k.R(3.5f, 6f), l = k.R(-0.3f, 0.3f);
                    k.Post(Leaf, x, 0, z, 0.12f, 0.1f, h * 0.5f, 5, l * 0.5f);
                    k.Post(Leaf, x + l * 0.5f, h * 0.5f, z, 0.13f, 0.07f, h * 0.5f, 5, l * 0.5f);
                    k.Sheet(Bloom, V(x + l, h * 0.9f, z), V(x + l + 0.25f, h * 0.8f, z + 0.1f), V(x + l + 0.25f, h * 0.68f, z), V(x + l + 0.05f, h * 0.78f, z));
                }
            });
            Add("vinetree", 3f, k =>
            {
                k.Post(Wood, 0, 0, 0, 0.6f, 0.4f, 5.4f, 7);
                Around(5, 0.3f, a => k.Bar(Wood, V(Mathf.Cos(a) * 1.4f, 0, Mathf.Sin(a) * 1.4f), V(Mathf.Cos(a) * 0.3f, 1.8f, Mathf.Sin(a) * 0.3f), 0.2f, 0.12f));
                k.Blob(Leaf, 0, 6f, 0, 2.6f, 1f, 2.5f, 7);
                k.Blob(Leaf, 0.5f, 7.1f, -0.3f, 1.6f, 0.8f, 1.5f);
                Around(5, 0f, a => k.Bar(Leaf, V(Mathf.Cos(a) * 1.8f, 5.7f, Mathf.Sin(a) * 1.8f), V(Mathf.Cos(a) * 1.9f, k.R(1.6f, 3.4f), Mathf.Sin(a) * 1.9f), 0.06f, 0.03f, 3));
            });
            Add("stiltroot", 2.2f, k =>
            {
                Around(6, 0.2f, a => k.Bar(Wood, V(Mathf.Cos(a) * 1.4f, -0.2f, Mathf.Sin(a) * 1.4f), V(0, 1.7f, 0), 0.1f, 0.14f));
                k.Post(Wood, 0, 1.6f, 0, 0.3f, 0.2f, 1.2f, 5);
                k.Blob(Leaf, 0, 3.4f, 0, 1.9f, 0.9f, 1.8f);
                k.Blob(Leaf, 0.6f, 4.1f, 0.2f, 1f, 0.6f, 1f, 5);
            });
            Add("orchardtree", 1.9f, k =>
            {
                k.Post(Wood, 0, 0, 0, 0.32f, 0.2f, 1.5f, 5, 0.15f);
                k.Blob(Bloom, 0.1f, 2.4f, 0, 1.6f, 1.1f, 1.5f, 7);
                k.Blob(Bloom, -0.5f, 3f, 0.4f, 0.9f, 0.7f, 0.9f, 5);
                Around(5, 0.5f, a => k.Blob(Accent, Mathf.Cos(a) * 1.5f, k.R(1.9f, 2.6f), Mathf.Sin(a) * 1.4f, 0.14f, 0.14f, 0.14f, 4));
            });
            Add("cactus", 1.2f, k =>
            {
                float h = k.R(2f, 3.2f);
                k.Post(Leaf, 0, 0, 0, 0.32f, 0.26f, h, 6);
                k.Bar(Leaf, 0, h * 0.4f, 0, 0.8f, h * 0.45f, 0, 0.18f, -1, 5); k.Bar(Leaf, 0.8f, h * 0.4f, 0, 0.8f, h * 0.8f, 0, 0.18f, 0.14f, 5);
                k.Bar(Leaf, 0, h * 0.55f, 0, -0.7f, h * 0.6f, 0, 0.16f, -1, 5); k.Bar(Leaf, -0.7f, h * 0.55f, 0, -0.7f, h * 0.88f, 0, 0.16f, 0.12f, 5);
                k.Spike(Bloom, 0, h, 0, 0.18f, 0.3f);
            });
            Add("bush", 1.2f, k =>
            {
                k.Blob(Leaf, 0, 0.45f, 0, 0.9f, 0.65f, 0.85f);
                k.Blob(Leaf, 0.5f, 0.35f, 0.35f, 0.55f, 0.45f, 0.55f, 5);
            });
            Add("tuft", 0.5f, k =>
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.05f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    k.Spike(Leaf, c * 0.14f, 0, s * 0.14f, 0.08f, k.R(0.4f, 0.85f), c * 0.28f, s * 0.28f);
                }
            });
            Add("reeds", 0.9f, k =>
            {
                for (int i = 0; i < 7; i++)
                {
                    float x = k.R(-0.55f, 0.55f), z = k.R(-0.55f, 0.55f), h = k.R(1f, 1.9f);
                    k.Spike(Leaf, x, 0, z, 0.05f, h, 0.1f);
                    if (i % 2 == 0) k.Post(Wood, x + 0.05f, h * 0.75f, z, 0.08f, 0.07f, 0.35f, 5);
                }
            });
            Add("fern", 1.1f, k => Around(7, k.R(0, 1), a =>
            {
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                var side = V(-s, 0, c) * 0.18f; var mid = V(c * 0.55f, 0.65f, s * 0.55f);
                k.Sheet(Leaf, Vector3.zero, mid - side, V(c, 0.35f, s), mid + side);
            }));
            Add("flowers", 1f, k =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float x = k.R(-0.55f, 0.55f), z = k.R(-0.55f, 0.55f), h = k.R(0.35f, 0.7f);
                    k.Spike(Leaf, x, 0, z, 0.06f, h);
                    k.Post(i % 2 == 0 ? Bloom : Accent, x, h - 0.1f, z, 0.05f, 0.17f, 0.14f, 5);
                }
            });
            Add("stump", 0.9f, k =>
            {
                k.Post(Wood, 0, 0, 0, 0.6f, 0.45f, 0.6f, 7, 0, 0, Plank);
                Around(3, 0.4f, a => k.Bar(Wood, V(Mathf.Cos(a) * 0.8f, 0, Mathf.Sin(a) * 0.8f), V(0, 0.3f, 0), 0.05f, 0.16f));
            });
            Add("log", 1.7f, k =>
            {
                k.Bar(Wood, -1.5f, 0.35f, 0, 1.4f, 0.35f, 0.1f, 0.36f, 0.32f, 6);
                k.Bar(Wood, 0.3f, 0.5f, 0, 0.6f, 1.1f, 0.3f, 0.1f, 0.05f);
                k.Blob(Leaf, -0.5f, 0.68f, 0, 0.5f, 0.14f, 0.3f, 5);
            });
            Add("briar", 1.9f, k =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float r = k.R(0.8f, 1.3f), z = i * 0.5f - 0.5f;
                    k.Hoop(Wood, 0, 0, z, r, 0.09f, 6, 0, 180);
                    for (int j = 1; j < 6; j++)
                    {
                        float a = j * 30f * Mathf.Deg2Rad;
                        k.Spike(Accent, Mathf.Cos(a) * r, Mathf.Sin(a) * r, z, 0.07f, 0.35f, Mathf.Cos(a) * 0.3f, k.R(-0.2f, 0.2f));
                    }
                }
            });
            Add("pads", 1.7f, k =>
            {
                k.Plate(Water, 0, 0.04f, 0, 1.6f, 8);
                for (int i = 0; i < 4; i++) k.Plate(Leaf, Mathf.Cos(i * 1.6f) * 0.95f, 0.08f, Mathf.Sin(i * 1.6f) * 0.95f, k.R(0.3f, 0.5f), 6);
                k.Post(Bloom, 0.9f, 0.1f, 0.1f, 0.06f, 0.24f, 0.22f, 5);
            });
            Add("hedge", 1.7f, k =>
            {
                k.Box(Leaf, 0, 0, 0, 3f, 1f, 0.8f, 0.92f, k.R(-0.08f, 0.08f));
                k.Blob(Leaf, -0.7f, 1f, 0, 0.6f, 0.25f, 0.4f, 5);
                k.Blob(Leaf, 0.6f, 1f, 0, 0.7f, 0.2f, 0.4f, 5);
            });
            Add("toadstool", 2.1f, k =>
            {
                float h = k.R(1.8f, 3.4f), l = k.R(-0.3f, 0.3f);
                k.Post(Pale, 0, 0, 0, 0.42f, 0.28f, h, 6, l);
                k.Post(Dark, l, h - 0.15f, 0, 0.3f, 1.6f, 0.2f, 7);
                k.Post(Bloom, l, h + 0.05f, 0, 1.75f, 1.1f, 0.6f, 7);
                k.Post(Bloom, l, h + 0.65f, 0, 1.1f, 0f, 0.45f, 7);
                Around(4, 0.4f, a => k.Blob(Glow, l + Mathf.Cos(a) * 1.35f, h + 0.42f, Mathf.Sin(a) * 1.35f, 0.2f, 0.12f, 0.2f, 4));
            });
            Add("shelfcap", 1.3f, k =>
            {
                k.Post(Wood, 0, 0, 0, 0.5f, 0.38f, 2.4f, 6);
                for (int i = 0; i < 4; i++) k.Post(i % 2 == 0 ? Bloom : Glow, Mathf.Cos(i * 2f) * 0.5f, 0.5f + i * 0.5f, Mathf.Sin(i * 2f) * 0.5f, 0.6f, 0.35f, 0.16f, 6);
            });
            Add("coralfan", 1.4f, k =>
            {
                for (int i = 0; i < 7; i++)
                {
                    float a = (25 + i * 21.7f) * Mathf.Deg2Rad, r = k.R(1.1f, 1.9f);
                    var p = V(Mathf.Cos(a) * r * 0.65f, Mathf.Sin(a) * r, k.R(-0.1f, 0.1f));
                    k.Bar(Bloom, V(0, 0, 0), p, 0.13f, 0.07f);
                    k.Blob(Bloom, p.x, p.y, p.z, 0.15f, 0.15f, 0.12f, 4);
                }
            });
            Add("coraltubes", 1.2f, k =>
            {
                for (int i = 0; i < 6; i++)
                {
                    float x = Mathf.Cos(i) * 0.5f, z = Mathf.Sin(i * 1.7f) * 0.5f, h = k.R(0.6f, 1.8f);
                    k.Post(i % 2 == 0 ? Accent : Bloom, x, 0, z, 0.16f, 0.26f, h, 6, x * 0.3f, z * 0.3f, Dark);
                }
            });
            Add("jelly", 0.9f, k => k.Moving(MotionKind.Bob, V(0, 3f, 0), 0.9f, 0.4f, m =>
            {
                m.Post(Glow, 0, 0, 0, 0.8f, 0.5f, 0.45f, 7);
                m.Post(Glow, 0, 0.45f, 0, 0.5f, 0f, 0.25f, 7);
                Around(6, 0f, a => m.Bar(Pale, V(Mathf.Cos(a) * 0.5f, 0, Mathf.Sin(a) * 0.5f), V(Mathf.Cos(a) * 0.6f, -k.R(0.9f, 1.6f), Mathf.Sin(a) * 0.6f), 0.05f, 0.02f, 3));
            }), true);
        }

        static void Conifer(PropBuilder k, bool snowy)
        {
            float h = k.R(3.6f, 5.2f), l = k.R(-0.25f, 0.25f);
            k.Post(Wood, 0, 0, 0, 0.3f, 0.2f, 1.1f, 5);
            for (int i = 0; i < 4; i++)
            {
                float t = i / 4f, r = Mathf.Lerp(1.4f, 0.55f, t), y = 0.8f + t * (h - 0.8f);
                k.Post(Leaf, l * t, y, 0, r, r * 0.25f, h * 0.36f, 7, l * 0.25f);
                if (snowy) k.Post(Pale, l * t, y + h * 0.13f, 0, r * 0.8f, 0f, h * 0.27f, 6, l * 0.25f);
            }
            if (!snowy) k.Post(Leaf, l, h, 0, 0.35f, 0f, 1.2f, 6);
        }

        static void AddRocks()
        {
            Add("pebbles", 0.9f, k =>
            {
                for (int i = 0; i < 4; i++) { float s = k.R(0.14f, 0.34f); k.Post(Stone, k.R(-0.45f, 0.45f), 0, k.R(-0.45f, 0.45f), s, 0f, s * k.R(1f, 1.7f), 4, s * 0.2f); }
            });
            Add("boulder", 1.7f, k =>
            {
                k.Blob(Stone, 0, 0.6f, 0, 1.3f, 1f, 1.15f, 6, 0.3f);
                k.Blob(Stone, 1f, 0.25f, 0.6f, 0.55f, 0.45f, 0.5f, 5, 0.3f);
            });
            Add("crag", 2f, k =>
            {
                k.Post(Stone, 0, 0, 0, 1.4f, 0.4f, k.R(3f, 4.5f), 6, k.R(-0.5f, 0.5f), 0.2f);
                k.Post(Stone, 0.9f, 0, 0.6f, 0.9f, 0.2f, 2.2f, 5, 0.2f);
                k.Post(Stone, -0.9f, 0, -0.4f, 0.8f, 0f, 1.6f, 5, -0.15f);
            });
            Add("rockarch", 3f, k =>
            {
                float[] w = { 0.75f, 0.6f, 0.5f, 0.48f, 0.5f, 0.6f, 0.75f };
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 30f * Mathf.Deg2Rad, b = (i + 1) * 30f * Mathf.Deg2Rad;
                    k.Bar(i % 2 == 0 ? Stone : Soil, Mathf.Cos(a) * 2f, Mathf.Sin(a) * 3f, 0, Mathf.Cos(b) * 2f, Mathf.Sin(b) * 3f, 0.1f, w[i], w[i + 1], 5);
                }
            });
            Add("hoodoo", 1.2f, k =>
            {
                float y = 0, r = 0.8f;
                for (int i = 0; i < 5; i++) { float h = k.R(0.6f, 1f), q = i == 4 ? 1.05f : k.R(0.4f, 0.75f); k.Post(i % 2 == 0 ? Stone : Soil, 0, y, 0, r, q, h, 6, k.R(-0.06f, 0.06f)); y += h; r = q; }
                k.Post(Stone, 0, y, 0, 1.05f, 0.7f, 0.5f, 6);
            });
            Add("slabstack", 1.6f, k =>
            {
                for (int i = 0; i < 4; i++) k.At(k.R(-0.12f, 0.12f), i * 0.42f, 0, k.R(-25, 25), 1, () => k.Box(i % 2 == 0 ? Stone : Soil, 0, 0, 0, 2f - i * 0.25f, 0.4f, 1.6f - i * 0.2f, 0.95f));
            });
            Add("iceshards", 1.1f, k =>
            {
                for (int i = 0; i < 6; i++) { float a = i * 1.05f, c = Mathf.Cos(a), s = Mathf.Sin(a); k.Post(i % 2 == 0 ? Water : Pale, c * 0.5f, 0, s * 0.5f, 0.32f, 0f, k.R(1.2f, 3f), 5, c * 0.5f, s * 0.5f); }
            });
            Add("iceblock", 1.6f, k => { k.Box(Water, 0, 0, 0, 1.9f, 1.4f, 1.5f, 0.85f, 0.12f, 0, Pale); k.At(1f, 0, 0.6f, 30, 0.45f, () => k.Box(Water, 0, 0, 0, 1.4f, 1.2f, 1.2f, 0.8f, 0, 0, Pale)); });
            Add("drift", 2f, k => { k.Blob(Pale, 0, 0.1f, 0, 1.9f, 0.7f, 1.2f, 7); k.Blob(Pale, 0.7f, 0.1f, 0.6f, 1f, 0.45f, 0.8f, 6); });
            Add("dunelet", 2.2f, k =>
            {
                Vector3 a = V(-2f, 0, 0.4f), b = V(2f, 0, 0.5f), c = V(0.2f, 0.95f, 0.1f), f = V(0, 0, 1.3f), g = V(0, 0, -1.7f), under = V(0, -1, 0);
                k.Tri(Ground, a, c, f, under); k.Tri(Ground, c, b, f, under); k.Tri(Ground, a, c, g, under); k.Tri(Ground, c, b, g, under);
            });
            Add("crystal", 1.2f, k =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.26f, c = i == 0 ? 0 : Mathf.Cos(a), s = i == 0 ? 0 : Mathf.Sin(a), h = i == 0 ? 3f : k.R(1f, 2f), r = i == 0 ? 0.45f : 0.26f;
                    var w = i % 2 == 0 ? Glow : Bloom;
                    k.Post(w, c * 0.45f, 0, s * 0.45f, r * 0.75f, r, h * 0.7f, 6, c * 0.4f, s * 0.4f);
                    k.Post(w, c * 0.85f, h * 0.7f, s * 0.85f, r, 0f, h * 0.3f, 6, c * 0.15f, s * 0.15f);
                }
            });
            Add("dripstone", 1.5f, k =>
            {
                k.Post(Stone, 0, 0, 0, 0.9f, 0.45f, 1.2f, 7); k.Post(Stone, 0, 1.2f, 0, 0.45f, 0f, 2.2f, 6);
                k.Post(Stone, 0.9f, 0, 0.4f, 0.45f, 0f, 1.5f, 5); k.Post(Stone, -0.7f, 0, 0.6f, 0.4f, 0f, 1f, 5);
            });
            Add("hangrock", 1.8f, k =>
            {
                k.Post(Stone, 0, 6f, 0, 0.05f, 1.2f, 3f, 6); k.Post(Stone, 0, 9f, 0, 1.2f, 1.6f, 0.8f, 6);
                k.Post(Stone, 0.9f, 7.4f, 0.4f, 0.03f, 0.5f, 1.8f, 5);
            }, true);
            Add("vent", 1.4f, k => { k.Post(Stone, 0, 0, 0, 1.1f, 0.5f, 1.7f, 7, 0.15f, 0, Glow); k.Post(Stone, -0.7f, 0, 0.5f, 0.5f, 0.25f, 0.9f, 6, 0, 0, Glow); });
            Add("hotpool", 2f, k =>
            {
                k.Post(Stone, 0, 0, 0, 1.95f, 1.6f, 0.3f, 8); k.Plate(Glow, 0, 0.34f, 0, 1.35f, 8);
                Around(7, 0f, a => k.Post(Stone, Mathf.Cos(a) * 1.45f, 0.2f, Mathf.Sin(a) * 1.45f, 0.3f, 0.15f, k.R(0.2f, 0.5f), 5));
            });
            Add("terracepool", 2.3f, k =>
            {
                for (int i = 0; i < 3; i++) { float r = 1.4f - i * 0.3f; k.Post(i % 2 == 0 ? Pale : Accent, -0.8f + i * 0.7f, i * 0.4f, 0, r, r * 0.92f, 0.42f, 8); k.Plate(Water, -0.8f + i * 0.7f, i * 0.4f + 0.45f, 0, r * 0.75f, 8); }
            });
            Add("saltmound", 1.8f, k => { k.Post(Pale, 0, 0, 0, 1.4f, 0f, 1.7f, 7); k.Post(Bloom, 0.8f, 0, 0.6f, 0.7f, 0f, 0.8f, 6); });
            Add("starstone", 1.8f, k =>
            {
                k.Post(Soil, 0, 0, 0, 1.7f, 1.2f, 0.35f, 8); k.Blob(Dark, 0, 0.9f, 0, 1f, 0.95f, 0.9f, 7, 0.35f);
                Around(4, 0.6f, a => k.Spike(Glow, Mathf.Cos(a) * 0.7f, 0.9f, Mathf.Sin(a) * 0.7f, 0.2f, 0.7f, Mathf.Cos(a) * 0.4f, Mathf.Sin(a) * 0.4f));
            });
            Add("ribs", 2f, k =>
            {
                k.Bar(Pale, 0, 0.12f, -1.9f, 0, 0.12f, 1.9f, 0.16f, 0.1f, 5);
                for (int i = 0; i < 5; i++) { float r = 1.2f - Mathf.Abs(i - 1.5f) * 0.2f; k.Hoop(Pale, 0, 0.1f, -1.4f + i * 0.7f, r, 0.09f, 6, 12, 168); }
            });
            Add("vertebrae", 1.9f, k =>
            {
                for (int i = 0; i < 6; i++) { float x = -1.5f + i * 0.6f, y = 0.3f + Mathf.Sin(i * 0.6f) * 0.5f; k.Blob(Pale, x, y, 0, 0.27f, 0.27f, 0.32f, 5); k.Spike(Pale, x, y + 0.15f, 0, 0.1f, 0.5f, -0.12f); }
            });
            Add("spiralshell", 1.4f, k =>
            {
                float r = 1f;
                for (int i = 0; i < 14; i++) { float a = i * 0.6f, b = a + 0.6f, q = r * 0.88f; k.Bar(i % 2 == 0 ? Pale : Stone, Mathf.Cos(a) * r, 1.15f + Mathf.Sin(a) * r, 0, Mathf.Cos(b) * q, 1.15f + Mathf.Sin(b) * q, 0, r * 0.28f, q * 0.28f, 5); r = q; }
            });
            Add("scallop", 0.9f, k =>
            {
                for (int i = 0; i < 6; i++) { float a = (15 + i * 25) * Mathf.Deg2Rad, b = a + 25 * Mathf.Deg2Rad; k.Tri(i % 2 == 0 ? Bloom : Pale, V(0, 0, 0), V(Mathf.Cos(a) * 0.8f, Mathf.Sin(a) * 0.8f, -0.3f), V(Mathf.Cos(b) * 0.8f, Mathf.Sin(b) * 0.8f, -0.3f), V(0, 0.4f, -1f)); k.Tri(Pale, V(0, 0, 0), V(Mathf.Cos(a) * 0.8f, Mathf.Sin(a) * 0.8f, -0.3f), V(Mathf.Cos(b) * 0.8f, Mathf.Sin(b) * 0.8f, -0.3f), V(0, 0.4f, 1f)); }
            });
            Add("cloudpuff", 2.7f, k => k.Moving(MotionKind.Bob, V(0, 1.5f, 0), 0.35f, 0.5f, m =>
            {
                m.Blob(Pale, 0, 0, 0, 1.7f, 0.8f, 1.2f, 7); m.Blob(Pale, 1.4f, -0.1f, 0.2f, 1f, 0.6f, 0.9f); m.Blob(Pale, -1.3f, 0f, -0.2f, 1.1f, 0.65f, 0.9f);
            }), true);
            Add("driftrock", 1.8f, k => k.Moving(MotionKind.Bob, V(0, 2f, 0), 0.5f, 0.6f, m =>
            {
                m.Post(Ground, 0, 0, 0, 1.5f, 1.3f, 0.3f, 7); m.Post(Soil, 0, -1.8f, 0, 0.2f, 1.5f, 1.8f, 7); m.Blob(Leaf, 0.3f, 0.6f, 0, 0.6f, 0.45f, 0.6f, 5);
            }), true);
        }
    }
}
