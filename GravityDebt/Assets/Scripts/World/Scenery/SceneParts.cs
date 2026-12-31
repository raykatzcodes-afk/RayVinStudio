using System;
using System.Collections.Generic;
using UnityEngine;
using static GravityDebt.World.Swatch;

namespace GravityDebt.World
{
    /// <summary>A piece of surroundings: Width along the track (X), Depth away from it. Fronts look towards +Z.</summary>
    internal sealed class ScenePart
    {
        public string Name;
        public float Width, Depth;
        public Action<PropBuilder> Draw;
    }

    /// <summary>
    /// Walls, houses, trees and litter that line the track. PropRecipes holds the props a biome is known for; these are
    /// the everyday things between them.
    /// </summary>
    internal static partial class SceneParts
    {
        static readonly Dictionary<string, ScenePart> ByName = new Dictionary<string, ScenePart>();
        public static IEnumerable<string> Names => ByName.Keys;
        public static ScenePart Find(string name)
        {
            if (ByName.TryGetValue(name, out var part)) return part;
            var prop = PropRecipes.Find(name);
            if (prop == null) return null;
            return ByName[name] = new ScenePart { Name = name, Width = prop.Radius * 2f, Depth = prop.Radius * 2f, Draw = prop.Draw };
        }

        static SceneParts()
        {
            AddEdges();
            AddHouses();
            AddGrowth();
            AddLitter();
        }

        static void Add(string name, float width, float depth, Action<PropBuilder> draw) =>
            ByName.Add(name, new ScenePart { Name = name, Width = width, Depth = depth, Draw = draw });

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>A flat patch on a wall that faces +Z.</summary>
        static void Panel(PropBuilder k, Swatch s, float x, float y, float z, float w, float h) =>
            k.Face(s, V(x - w / 2, y, z), V(x + w / 2, y, z), V(x + w / 2, y + h, z), V(x - w / 2, y + h, z), V(x, y + h / 2, z - 1f));

        // ---- what runs along the edge: 2.4 m lengths, rooted half a metre down so slopes do not show under them ----

        static void AddEdges()
        {
            const float L = 2.4f;
            Add("drystone", L, 0.7f, k =>
            {
                k.Box(Stone, 0, -0.6f, 0, L + 0.04f, 1.15f, 0.55f, 0.94f);
                for (int i = 0; i < 5; i++) k.Box(Rock, -L / 2 + 0.24f + i * 0.48f, 0.53f, 0, 0.46f, k.R(0.16f, 0.3f), k.R(0.42f, 0.55f), 0.8f, k.R(-0.04f, 0.04f));
                if (k.Chance(0.6f)) k.Blob(Leaf, k.R(-0.8f, 0.8f), 0.02f, 0.32f, 0.3f, 0.22f, 0.2f, 5);
            });
            Add("lowwall", L, 0.8f, k =>
            {
                k.Box(Stone, 0, -0.6f, 0, L + 0.04f, 1.3f, 0.5f);
                k.Box(Paving, 0, 0.68f, 0, L + 0.04f, 0.14f, 0.68f, 0.96f);
                k.Box(Stone, -L / 2, -0.6f, 0, 0.62f, 1.75f, 0.68f); k.Post(Paving, -L / 2, 1.14f, 0, 0.5f, 0f, 0.36f, 4);
            });
            Add("picket", L, 0.3f, k =>
            {
                for (int i = 0; i < 7; i++)
                {
                    float x = -L / 2 + 0.17f + i * 0.343f, h = k.R(0.8f, 0.95f), l = k.R(-0.03f, 0.03f);
                    k.Box(Plank, x, -0.4f, 0, 0.2f, h + 0.4f, 0.06f, 1f, l); k.Post(Plank, x + l, h, 0, 0.13f, 0f, 0.14f, 4);
                }
                k.Box(Wood, 0, 0.22f, -0.06f, L + 0.05f, 0.1f, 0.07f); k.Box(Wood, 0, 0.6f, -0.06f, L + 0.05f, 0.1f, 0.07f);
            });
            Add("postrail", L, 0.4f, k =>
            {
                foreach (float x in new[] { -L / 2, 0f }) { k.Post(Wood, x, -0.6f, 0, 0.13f, 0.11f, 1.75f, 5, k.R(-0.06f, 0.06f), 0, Plank); }
                foreach (float y in new[] { 0.4f, 0.85f }) k.Bar(Plank, -L / 2 - 0.1f, y + k.R(-0.05f, 0.05f), 0.1f, L / 2 + 0.1f, y + k.R(-0.05f, 0.05f), 0.1f, 0.075f);
                Tuft(k, -L / 2 + 0.2f, 0.15f, 0.5f); Tuft(k, 0.2f, -0.1f, 0.45f);
            });
            Add("hedgerow", L, 1.2f, k =>
            {
                k.Box(Hedge, 0, -0.4f, 0, L + 0.1f, 1.5f, 0.95f, 0.9f, k.R(-0.06f, 0.06f));
                for (int i = 0; i < 3; i++) k.Blob(Hedge, -0.8f + i * 0.8f, 1.08f, k.R(-0.1f, 0.1f), k.R(0.45f, 0.6f), k.R(0.18f, 0.32f), 0.45f, 6);
                for (int i = 0; i < 4; i++) k.Blob(i % 2 == 0 ? Bloom : Petal, k.R(-1.1f, 1.1f), k.R(0.3f, 1.1f), 0.47f, 0.09f, 0.09f, 0.07f, 4);
            });
            Add("shrubs", L, 1.3f, k =>
            {
                for (int i = 0; i < 4; i++) { float r = k.R(0.4f, 0.75f); k.Blob(Leaf, -0.95f + i * 0.62f, r * 0.45f, k.R(-0.2f, 0.2f), r, r * k.R(0.75f, 1f), r * 0.85f, 6, 0.28f); }
                for (int i = 0; i < 4; i++) k.Blob(i % 2 == 0 ? Bloom : Accent, k.R(-1f, 1f), k.R(0.4f, 0.75f), k.R(0.3f, 0.5f), 0.08f, 0.08f, 0.08f, 4);
                Tuft(k, k.R(-1f, 1f), 0.5f, 0.5f);
            });
            Add("roperail", L, 0.4f, k =>
            {
                k.Post(Wood, -L / 2, -1.2f, 0, 0.16f, 0.14f, 2.2f, 6, 0, 0, Plank); k.Post(Pale, -L / 2, 0.72f, 0, 0.18f, 0.18f, 0.12f, 6);
                for (int i = 0; i < 4; i++) { float a = i / 4f, b = (i + 1) / 4f; k.Bar(Thatch, -L / 2 + a * L, 0.8f - Mathf.Sin(a * Mathf.PI) * 0.3f, 0, -L / 2 + b * L, 0.8f - Mathf.Sin(b * Mathf.PI) * 0.3f, 0, 0.045f); }
            });
            Add("bollards", L, 0.8f, k =>
            {
                k.Box(Paving, 0, -1.4f, 0, L + 0.04f, 1.55f, 0.75f, 1f);
                k.Post(Metal, -0.7f, 0.15f, 0, 0.2f, 0.15f, 0.45f, 6); k.Post(Metal, -0.7f, 0.6f, 0, 0.26f, 0.22f, 0.12f, 6);
                if (k.Chance(0.4f)) k.Hoop(Thatch, 0.5f, 0.32f, 0.1f, 0.2f, 0.06f, 6);
            });
            Add("snowbank", L, 1.7f, k =>
            {
                for (int i = 0; i < 3; i++) k.Blob(Pale, -0.8f + i * 0.8f, 0.05f, k.R(-0.2f, 0.2f), k.R(0.75f, 1f), k.R(0.45f, 0.85f), k.R(0.6f, 0.8f), 7, 0.2f);
                if (k.Chance(0.5f)) k.Post(Rock, k.R(-0.8f, 0.8f), 0, 0.4f, 0.35f, 0.08f, k.R(0.5f, 0.9f), 5, 0.1f);
                if (k.Chance(0.4f)) { k.Post(Wood, 0.9f, 0, 0.3f, 0.07f, 0.06f, 1.7f, 5, 0.06f); k.Box(Accent, 0.96f, 1.35f, 0.3f, 0.2f, 0.3f, 0.1f); }
            });
            Add("driftwood", L, 1f, k =>
            {
                k.Bar(Bark, -1.2f, 0.1f, 0.1f, 1.1f, 0.25f, -0.1f, 0.2f, 0.13f, 6); k.Bar(Bark, 0.3f, 0.2f, 0, 0.8f, 0.85f, 0.2f, 0.09f, 0.03f);
                Tuft(k, -0.7f, 0.35f, 0.7f); Tuft(k, 0.9f, -0.2f, 0.6f); Tuft(k, 0.1f, 0.4f, 0.5f);
                k.Post(Rock, -0.2f, -0.1f, 0.35f, 0.25f, 0.08f, 0.35f, 5);
            });
            Add("ironrail", L, 0.6f, k =>
            {
                k.Box(Stone, 0, -0.6f, 0, L + 0.04f, 0.95f, 0.45f);
                for (int i = 0; i < 6; i++) { float x = -L / 2 + 0.2f + i * 0.4f; k.Post(Metal, x, 0.35f, 0, 0.04f, 0.04f, 0.85f, 4); k.Spike(Metal, x, 1.2f, 0, 0.08f, 0.2f); }
                k.Bar(Metal, -L / 2, 1.1f, 0, L / 2, 1.1f, 0, 0.045f);
                k.Box(Stone, -L / 2, -0.6f, 0, 0.5f, 2.1f, 0.55f, 0.95f); k.Blob(Rock, -L / 2, 1.68f, 0, 0.24f, 0.22f, 0.24f, 6);
            });
            Add("reedbed", L, 1.3f, k =>
            {
                for (int i = 0; i < 16; i++) { float x = k.R(-1.2f, 1.2f), z = k.R(-0.5f, 0.5f), h = k.R(0.9f, 2f); k.Spike(Grass, x, -0.5f, z, 0.07f, h + 0.5f, k.R(-0.2f, 0.25f), k.R(-0.1f, 0.1f)); if (i % 4 == 0) k.Post(Wood, x, h * 0.8f, z, 0.08f, 0.07f, 0.35f, 5); }
            });
            Add("rootknot", L, 1.3f, k =>
            {
                for (int i = 0; i < 4; i++)
                {
                    float x = -1.1f + i * 0.65f, z = k.R(-0.25f, 0.25f), h = k.R(0.45f, 1f), r = k.R(0.13f, 0.22f);
                    var a = V(x - 0.5f, -0.3f, z); var b = V(x, h, z + k.R(-0.2f, 0.2f)); var c = V(x + 0.75f, -0.3f, z + k.R(-0.3f, 0.3f));
                    k.Bar(Bark, a, b, r * 1.2f, r, 5); k.Bar(Bark, b, c, r, r * 0.8f, 5);
                }
                k.Blob(Leaf, k.R(-0.6f, 0.6f), 0.2f, 0.3f, 0.5f, 0.3f, 0.4f, 5); Tuft(k, 0.8f, 0.3f, 0.5f);
            });
            Add("coralbank", L, 1.3f, k =>
            {
                k.Blob(Rock, 0, 0, 0, 1.25f, 0.45f, 0.6f, 7, 0.25f);
                for (int i = 0; i < 6; i++) { float x = -1f + i * 0.4f, h = k.R(0.4f, 1.1f); k.Post(i % 3 == 0 ? Accent : i % 3 == 1 ? Bloom : Petal, x, 0.1f, k.R(-0.2f, 0.3f), 0.1f, 0.18f, h, 6, k.R(-0.15f, 0.15f), 0, Dark); }
            });
            Add("bonefence", L, 0.7f, k =>
            {
                for (int i = 0; i < 4; i++) { float x = -0.95f + i * 0.62f, h = k.R(1f, 1.6f); k.Post(Pale, x, -0.4f, 0, 0.13f, 0.08f, h * 0.6f + 0.4f, 5, 0, 0.12f); k.Post(Pale, x, h * 0.6f, 0.12f, 0.08f, 0.02f, h * 0.4f, 5, 0, -0.2f); }
                k.Bar(Wood, -L / 2, 0.45f, 0.06f, L / 2, 0.5f, 0.06f, 0.06f); k.Blob(Rock, 0.5f, 0, 0.2f, 0.35f, 0.25f, 0.3f, 5);
            });
            Add("rockline", L, 1.5f, k =>
            {
                for (int i = 0; i < 4; i++) { float r = k.R(0.32f, 0.7f); k.Blob(Rock, -0.95f + i * 0.63f, r * 0.3f, k.R(-0.25f, 0.25f), r, r * k.R(0.7f, 1.1f), r * 0.85f, 6, 0.32f); }
                Tuft(k, k.R(-1f, 1f), 0.5f, 0.55f); Tuft(k, k.R(-1f, 1f), 0.5f, 0.4f);
            });
            Add("neonrail", L, 0.6f, k =>
            {
                k.Box(Dark, 0, -0.5f, 0, L + 0.02f, 0.85f, 0.4f, 0.9f); k.Box(Glow, 0, 0.35f, 0, L + 0.02f, 0.07f, 0.2f);
                k.Post(Metal, -L / 2, 0.35f, 0, 0.07f, 0.06f, 0.8f, 5); k.Bar(Metal, -L / 2, 1.12f, 0, L / 2, 1.12f, 0, 0.05f); k.Bar(Accent, -L / 2, 0.78f, 0, L / 2, 0.78f, 0, 0.03f);
            });
            Add("sandbags", L, 0.9f, k =>
            {
                for (int r = 0; r < 2; r++) for (int i = 0; i < 4 - r; i++) k.Blob(Thatch, -0.9f + i * 0.6f + r * 0.3f, 0.14f + r * 0.26f, 0, 0.36f, 0.18f, 0.26f, 6, 0.12f);
                Tuft(k, 1f, 0.3f, 0.5f);
            });
            Add("planters", L, 0.9f, k =>
            {
                k.Box(Stone, 0, -0.5f, 0, 2.1f, 1f, 0.75f, 0.96f, 0, 0, Dirt);
                for (int i = 0; i < 4; i++) { k.Blob(Leaf, -0.75f + i * 0.5f, 0.68f, 0, 0.32f, k.R(0.25f, 0.42f), 0.3f, 5); k.Blob(i % 2 == 0 ? Bloom : Petal, -0.72f + i * 0.5f, 0.86f, 0.2f, 0.12f, 0.1f, 0.1f, 4); }
            });
            Add("stakes", L, 0.8f, k =>
            {
                for (int i = 0; i < 5; i++) { float x = -0.96f + i * 0.48f, h = k.R(1.2f, 1.7f), l = k.R(-0.08f, 0.08f); k.Post(Bark, x, -0.5f, 0, 0.2f, 0.18f, h + 0.5f, 5, l); k.Post(Plank, x + l, h, 0, 0.18f, 0f, 0.35f, 5); }
                k.Bar(Thatch, -L / 2, 0.85f, 0.16f, L / 2, 0.9f, 0.16f, 0.07f);
            });
            Add("saltridge", L, 1.3f, k =>
            {
                for (int i = 0; i < 3; i++) k.Post(i % 2 == 0 ? Pale : Petal, -0.8f + i * 0.8f, -0.1f, k.R(-0.2f, 0.2f), k.R(0.6f, 0.8f), 0.08f, k.R(0.5f, 0.95f), 7, k.R(-0.1f, 0.1f));
                k.Bar(Wood, 0.2f, 0, 0.4f, 0.5f, 1.2f, 0.2f, 0.04f); k.Box(Plank, 0.52f, 1.2f, 0.2f, 0.3f, 0.35f, 0.05f);
            });
            Add("basalt", L, 1.4f, k =>
            {
                for (int i = 0; i < 9; i++) { float x = -1.05f + (i % 5) * 0.5f + (i / 5) * 0.25f, z = i < 5 ? -0.2f : 0.24f; k.Post(Rock, x, -0.5f, z, 0.29f, 0.28f, k.R(0.7f, 1.7f), 6); }
                if (k.Chance(0.5f)) k.Post(Glow, 0.3f, -0.05f, 0.55f, 0.16f, 0.1f, 0.12f, 6);
            });
            Add("crystalbank", L, 1.3f, k =>
            {
                k.Blob(Rock, 0, 0, 0, 1.2f, 0.4f, 0.55f, 7, 0.25f);
                for (int i = 0; i < 5; i++) { float x = -0.9f + i * 0.45f, h = k.R(0.4f, 1.3f), l = k.R(-0.25f, 0.25f); k.Post(i % 2 == 0 ? Glow : Petal, x, 0.1f, k.R(-0.1f, 0.25f), 0.1f, 0.15f, h * 0.7f, 5, l); k.Post(i % 2 == 0 ? Glow : Petal, x + l, 0.1f + h * 0.7f, 0.1f, 0.15f, 0f, h * 0.3f, 5); }
            });
            Add("mossbank", L, 1.5f, k =>
            {
                for (int i = 0; i < 3; i++) k.Blob(i == 1 ? Grass : Rock, -0.75f + i * 0.75f, 0, k.R(-0.15f, 0.15f), k.R(0.6f, 0.85f), k.R(0.4f, 0.8f), 0.6f, 6, 0.25f);
                for (int i = 0; i < 3; i++) { float x = k.R(-1f, 1f), h = k.R(0.25f, 0.6f); k.Post(Pale, x, 0.1f, 0.45f, 0.06f, 0.05f, h, 5); k.Post(i % 2 == 0 ? Bloom : Glow, x, h, 0.45f, 0.22f, 0.04f, 0.16f, 6); }
            });
            Add("pitprops", L, 0.8f, k =>
            {
                k.Bar(Wood, -L / 2, -0.4f, 0, -L / 2 + 0.05f, 1.25f, 0, 0.13f, 0.11f, 5); k.Bar(Plank, -L / 2, 1f, 0, L / 2, 1.05f, 0, 0.1f); k.Bar(Plank, -L / 2, 0.5f, 0, L / 2, 0.45f, 0, 0.09f);
                k.Blob(Rock, 0.3f, 0, 0.25f, 0.5f, 0.35f, 0.4f, 5, 0.3f); if (k.Chance(0.5f)) k.Post(Glow, -0.2f, 0.25f, 0.4f, 0.16f, 0f, 0.3f, 4);
            });
            Add("pipework", L, 0.9f, k =>
            {
                k.Bar(Metal, -L / 2, 0.35f, 0, L / 2, 0.35f, 0, 0.24f, -1, 7); k.Bar(Accent, -L / 2, 0.8f, -0.15f, L / 2, 0.8f, -0.15f, 0.12f, -1, 6);
                k.Bar(Metal, -0.1f, 0.35f, 0, 0.1f, 0.35f, 0, 0.32f, -1, 7); k.Post(Metal, 0.7f, 0.5f, 0.05f, 0.05f, 0.05f, 0.4f, 5); k.Hoop(Accent, 0.7f, 0.95f, 0.05f, 0.17f, 0.04f, 7);
                k.Box(Stone, -L / 2, -0.5f, 0, 0.3f, 0.8f, 0.6f);
            });
            Add("puffbank", L, 1.6f, k => { for (int i = 0; i < 3; i++) k.Blob(Pale, -0.8f + i * 0.8f, 0, k.R(-0.15f, 0.15f), k.R(0.65f, 0.9f), k.R(0.4f, 0.75f), 0.65f, 7, 0.12f); });
            Add("crop", L, 1.5f, k =>
            {
                for (int r = 0; r < 2; r++) for (int i = 0; i < 7; i++) k.Spike(i % 3 == 0 ? Bloom : Thatch, -1.05f + i * 0.35f, -0.1f, -0.4f + r * 0.7f, 0.14f, k.R(0.8f, 1.35f), k.R(-0.15f, 0.15f), k.R(-0.1f, 0.1f));
            });
        }

        static void Tuft(PropBuilder k, float x, float z, float h)
        {
            for (int i = 0; i < 4; i++) { float a = i * 1.57f + 0.4f; k.Spike(Grass, x + Mathf.Cos(a) * 0.07f, -0.05f, z + Mathf.Sin(a) * 0.07f, 0.06f, h * k.R(0.7f, 1.1f), Mathf.Cos(a) * h * 0.35f, Mathf.Sin(a) * h * 0.35f); }
        }

        // ---- trees and rocks bigger than the props of the same kind ----

        static void AddGrowth()
        {
            Add("oak", 5.4f, 5.4f, k =>
            {
                float h = k.R(3f, 4.2f), l = k.R(-0.5f, 0.5f);
                k.Post(Bark, 0, -0.5f, 0, 0.75f, 0.42f, 1.3f, 7); k.Post(Bark, 0, 0.8f, 0, 0.42f, 0.32f, h - 0.6f, 7, l);
                for (int i = 0; i < 4; i++) { float a = i * 1.57f + 0.3f; k.Bar(Bark, V(Mathf.Cos(a) * 0.95f, -0.25f, Mathf.Sin(a) * 0.95f), V(Mathf.Cos(a) * 0.25f, 0.7f, Mathf.Sin(a) * 0.25f), 0.13f, 0.18f); }
                k.Bar(Bark, l, h * 0.75f, 0, l + 1.3f, h + 0.9f, 0.5f, 0.17f, 0.09f); k.Bar(Bark, l, h * 0.85f, 0, l - 1.1f, h + 1f, -0.5f, 0.17f, 0.09f);
                k.Blob(Leaf, l, h + 1.7f, 0, 1.75f, 1.35f, 1.7f, 7, 0.25f);
                for (int i = 0; i < 5; i++) { float a = i * 1.257f + k.R(0f, 0.5f), r = k.R(0.95f, 1.25f); k.Blob(Leaf, l + Mathf.Cos(a) * 1.25f, h + k.R(0.5f, 1.1f), Mathf.Sin(a) * 1.25f, r, r * 0.8f, r, 6, 0.25f); }
            });
            Add("tallfir", 4f, 4f, k => Fir(k, false));
            Add("snowfir", 4f, 4f, k => Fir(k, true));
            Add("scrubtree", 3.2f, 3.2f, k =>
            {
                float l = k.R(0.3f, 0.7f);
                k.Post(Bark, 0, -0.4f, 0, 0.28f, 0.18f, 1.9f, 5, l); k.Bar(Bark, l, 1.4f, 0, l + 0.6f, 2.4f, 0.3f, 0.12f, 0.06f);
                k.Blob(Leaf, l + 0.1f, 2.4f, -0.2f, 1.05f, 0.7f, 1f, 6, 0.25f); k.Blob(Leaf, l + 0.55f, 2.8f, 0.3f, 0.8f, 0.55f, 0.75f, 6, 0.25f);
            });
            Add("bluff", 6.4f, 5f, k =>
            {
                float h = k.R(3f, 5.5f);
                k.Post(Rock, 0, -1f, 0, 2.3f, 1.7f, h + 1f, 7, k.R(-0.4f, 0.4f), -0.3f, Grass);
                k.Post(Rock, 1.6f, -1f, 0.5f, 1.3f, 0.9f, h * 0.6f + 1f, 6, 0.1f, 0, Grass); k.Post(Rock, -1.7f, -1f, 0.4f, 1.2f, 0.7f, h * 0.45f + 1f, 6, -0.1f, 0, Grass);
                k.Blob(Rock, 0.6f, 0.1f, 1.9f, 0.6f, 0.45f, 0.5f, 5, 0.3f);
            });
            Add("cavepillar", 4f, 4f, k =>
            {
                float h = k.R(9f, 13f), l = k.R(-0.6f, 0.6f);
                k.Post(Rock, 0, -1f, 0, 1.8f, 0.85f, h * 0.45f + 1f, 7, l * 0.5f); k.Post(Rock, l * 0.5f, h * 0.45f, 0, 0.85f, 1.8f, h * 0.55f, 7, l * 0.5f);
                k.Post(Rock, 1f, -0.5f, 0.6f, 0.6f, 0f, 2.3f, 5);
            });
            Add("giantcap", 6f, 6f, k =>
            {
                float h = k.R(4.2f, 6.4f), l = k.R(-0.6f, 0.6f);
                k.Post(Pale, 0, -0.5f, 0, 0.75f, 0.45f, h + 0.5f, 7, l); k.Post(Dark, l, h - 0.35f, 0, 0.5f, 2.6f, 0.45f, 8);
                k.Post(Bloom, l, h + 0.1f, 0, 2.8f, 1.9f, 0.9f, 8); k.Post(Bloom, l, h + 1f, 0, 1.9f, 0.2f, 0.7f, 8);
                for (int i = 0; i < 6; i++) { float a = i * 1.05f; k.Blob(i % 2 == 0 ? Glow : Pale, l + Mathf.Cos(a) * 2.2f, h + 0.65f, Mathf.Sin(a) * 2.2f, 0.3f, 0.18f, 0.3f, 5); }
                k.Post(Pale, 1f, -0.3f, 0.8f, 0.2f, 0.14f, 1.4f, 5); k.Post(Bloom, 1f, 1f, 0.8f, 0.7f, 0f, 0.5f, 7);
            });
            Add("boughtree", 6f, 6f, k =>
            {
                // Tall trunk with leaf shelves at several heights, for woods whose track runs up among the branches.
                float h = k.R(9f, 13f), l = k.R(-0.5f, 0.5f);
                k.Post(Bark, 0, -1f, 0, 1.1f, 0.6f, h * 0.5f + 1f, 7, l * 0.5f); k.Post(Bark, l * 0.5f, h * 0.5f, 0, 0.6f, 0.3f, h * 0.5f, 6, l * 0.5f);
                for (int i = 0; i < 5; i++) { float a = i * 2.3f, y = h * (0.35f + i * 0.13f), r = k.R(1.3f, 1.8f); k.Bar(Bark, V(l * 0.5f, y - 0.6f, 0), V(Mathf.Cos(a) * 1.3f, y, Mathf.Sin(a) * 1.3f), 0.2f, 0.1f); k.Blob(Leaf, Mathf.Cos(a) * 1.35f, y + 0.3f, Mathf.Sin(a) * 1.35f, r, r * 0.6f, r, 7, 0.25f); }
                k.Blob(Leaf, l, h + 0.2f, 0, 2.1f, 1.3f, 2f, 7, 0.25f);
            });
            Add("icespire", 3.6f, 3.6f, k => { for (int i = 0; i < 6; i++) { float a = i * 1.05f, r = i == 0 ? 0f : 0.8f, h = i == 0 ? k.R(4.5f, 7f) : k.R(1.6f, 4f); k.Post(i % 2 == 0 ? Water : Pale, Mathf.Cos(a) * r, -0.5f, Mathf.Sin(a) * r, i == 0 ? 0.8f : 0.5f, 0f, h, 5, Mathf.Cos(a) * r * 0.5f, Mathf.Sin(a) * r * 0.5f); } });
            Add("cloudbank", 6f, 4f, k => { for (int i = 0; i < 5; i++) { float r = k.R(1f, 1.7f); k.Blob(Pale, -1.8f + i * 0.9f, r * 0.2f, k.R(-0.6f, 0.6f), r, r * 0.7f, r * 0.9f, 7, 0.12f); } });
        }

        static void Fir(PropBuilder k, bool snowy)
        {
            float h = k.R(5.5f, 8.5f), l = k.R(-0.35f, 0.35f);
            k.Post(Bark, 0, -0.5f, 0, 0.42f, 0.28f, 2f, 6);
            int tiers = 5;
            for (int i = 0; i < tiers; i++)
            {
                float t = i / (float)tiers, r = Mathf.Lerp(1.85f, 0.65f, t), y = 0.9f + t * (h - 1.6f), step = h * 0.3f;
                k.Post(Needle, l * t, y, 0, r, r * 0.22f, step, 8, l * 0.2f);
                if (snowy) k.Post(Pale, l * t + 0.02f, y + step * 0.34f, 0, r * 0.78f, r * 0.12f, step * 0.72f, 7, l * 0.2f);
            }
            k.Post(snowy ? Pale : Needle, l, h - 0.4f, 0, 0.42f, 0f, 1.4f, 6);
        }

        // ---- litter: low, light, sometimes on the track itself ----

        static void AddLitter()
        {
            Add("grass", 0.6f, 0.6f, k => { for (int i = 0; i < 5; i++) { float a = i * 1.257f + 0.2f, c = Mathf.Cos(a), s = Mathf.Sin(a), h = k.R(0.2f, 0.42f); Blade(k, Grass, c * 0.07f, s * 0.07f, a, 0.075f, h, 0.16f); } });
            Add("longgrass", 0.9f, 0.9f, k => { for (int i = 0; i < 8; i++) { float a = i * 0.785f + 0.2f, r = 0.05f + 0.12f * (i % 2), h = k.R(0.45f, 0.95f); Blade(k, Grass, Mathf.Cos(a) * r, Mathf.Sin(a) * r, a, 0.09f, h, 0.3f); } });
            Add("daisies", 0.9f, 0.9f, k =>
            {
                for (int i = 0; i < 5; i++) { float x = k.R(-0.35f, 0.35f), z = k.R(-0.35f, 0.35f), h = k.R(0.15f, 0.32f); Blade(k, Grass, x, z, i, 0.05f, h, 0.02f); var w = i % 3 == 0 ? Bloom : i % 3 == 1 ? Pale : Petal; k.Post(w, x, h, z, 0.03f, 0.1f, 0.05f, 5); }
            });
            Add("gravel", 0.8f, 0.8f, k => { for (int i = 0; i < 4; i++) { float s = k.R(0.05f, 0.13f); k.Post(Rock, k.R(-0.35f, 0.35f), -0.02f, k.R(-0.35f, 0.35f), s, s * 0.4f, s * 0.9f, 5); } });
            Add("stones", 1f, 1f, k => { for (int i = 0; i < 3; i++) { float s = k.R(0.12f, 0.3f); k.Blob(Rock, k.R(-0.3f, 0.3f), s * 0.3f, k.R(-0.3f, 0.3f), s, s * 0.7f, s * 0.9f, 5, 0.3f); } });
            Add("leaves", 1.2f, 1.2f, k => { for (int i = 0; i < 9; i++) Scrap(k, i % 3 == 0 ? Bloom : i % 3 == 1 ? Accent : Leaf, k.R(-0.55f, 0.55f), k.R(-0.55f, 0.55f), k.R(0.05f, 0.1f)); });
            Add("petals", 1.2f, 1.2f, k => { for (int i = 0; i < 8; i++) Scrap(k, i % 3 == 0 ? Pale : Bloom, k.R(-0.55f, 0.55f), k.R(-0.55f, 0.55f), k.R(0.04f, 0.075f)); });
            Add("twigs", 1f, 1f, k => { for (int i = 0; i < 3; i++) { float x = k.R(-0.3f, 0.3f), z = k.R(-0.3f, 0.3f), a = k.R(0f, 3.1f); k.Bar(Bark, x, 0.03f, z, x + Mathf.Cos(a) * 0.35f, 0.05f, z + Mathf.Sin(a) * 0.35f, 0.025f, 0.012f, 3); } });
            Add("shells", 0.8f, 0.8f, k =>
            {
                for (int i = 0; i < 3; i++) { float x = k.R(-0.3f, 0.3f), z = k.R(-0.3f, 0.3f), s = k.R(0.07f, 0.13f); k.Post(i % 2 == 0 ? Pale : Bloom, x, -0.01f, z, s, s * 0.25f, s * 0.6f, 6); }
                if (k.Chance(0.4f)) for (int i = 0; i < 5; i++) { float a = i * 1.257f; k.Tri(Accent, V(Mathf.Cos(a) * 0.17f, 0.02f, Mathf.Sin(a) * 0.17f), V(Mathf.Cos(a + 1.2f) * 0.05f, 0.04f, Mathf.Sin(a + 1.2f) * 0.05f), V(Mathf.Cos(a - 1.2f) * 0.05f, 0.04f, Mathf.Sin(a - 1.2f) * 0.05f), V(0, -1, 0)); }
            });
            Add("snowlump", 1f, 1f, k => { k.Blob(Pale, 0, 0.02f, 0, k.R(0.25f, 0.42f), k.R(0.12f, 0.24f), 0.3f, 6, 0.2f); k.Blob(Pale, 0.3f, 0, 0.2f, 0.18f, 0.1f, 0.16f, 5); });
            Add("frosttuft", 0.7f, 0.7f, k => { for (int i = 0; i < 5; i++) { float a = i * 1.257f; Blade(k, i % 2 == 0 ? Pale : Grass, Mathf.Cos(a) * 0.06f, Mathf.Sin(a) * 0.06f, a, 0.06f, k.R(0.2f, 0.4f), 0.14f); } });
            Add("sprouts", 0.8f, 0.8f, k => { for (int i = 0; i < 3; i++) { float x = k.R(-0.25f, 0.25f), z = k.R(-0.25f, 0.25f), h = k.R(0.1f, 0.26f); k.Post(Pale, x, 0, z, 0.035f, 0.03f, h, 4); k.Post(i % 2 == 0 ? Bloom : Glow, x, h, z, 0.11f, 0.01f, 0.09f, 6); } });
            Add("cinders", 0.9f, 0.9f, k => { for (int i = 0; i < 5; i++) { float s = k.R(0.04f, 0.11f); k.Post(i % 3 == 0 ? Glow : Rock, k.R(-0.35f, 0.35f), -0.02f, k.R(-0.35f, 0.35f), s, s * 0.3f, s, 4); } });
            Add("shardbits", 0.8f, 0.8f, k => { for (int i = 0; i < 4; i++) k.Spike(i % 2 == 0 ? Glow : Petal, k.R(-0.3f, 0.3f), -0.02f, k.R(-0.3f, 0.3f), 0.06f, k.R(0.1f, 0.28f), k.R(-0.08f, 0.08f), k.R(-0.08f, 0.08f)); });
            Add("bonebits", 0.9f, 0.9f, k => { for (int i = 0; i < 3; i++) { float x = k.R(-0.3f, 0.3f), z = k.R(-0.3f, 0.3f), a = k.R(0, 3f); k.Bar(Pale, x, 0.04f, z, x + Mathf.Cos(a) * 0.26f, 0.04f, z + Mathf.Sin(a) * 0.26f, 0.035f, 0.025f, 4); } });
            Add("drygrass", 0.8f, 0.8f, k => { for (int i = 0; i < 6; i++) { float a = i * 1.047f; Blade(k, Thatch, Mathf.Cos(a) * 0.08f, Mathf.Sin(a) * 0.08f, a, 0.07f, k.R(0.25f, 0.55f), 0.2f); } });
            Add("bolts", 0.8f, 0.8f, k => { for (int i = 0; i < 3; i++) k.Post(Metal, k.R(-0.3f, 0.3f), 0, k.R(-0.3f, 0.3f), 0.06f, 0.06f, 0.05f, 6); k.Bar(Metal, -0.1f, 0.03f, 0.1f, 0.2f, 0.03f, 0.25f, 0.025f); });
            Add("puffs", 1f, 1f, k => { k.Blob(Pale, 0, 0.05f, 0, 0.35f, 0.16f, 0.28f, 6, 0.1f); k.Blob(Pale, 0.28f, 0.03f, 0.1f, 0.2f, 0.1f, 0.18f, 5, 0.1f); });
            Add("chips", 0.9f, 0.9f, k => { for (int i = 0; i < 4; i++) k.At(k.R(-0.3f, 0.3f), 0, k.R(-0.3f, 0.3f), k.R(0, 180), 1, () => k.Box(Stone, 0, -0.02f, 0, k.R(0.08f, 0.2f), k.R(0.05f, 0.11f), 0.1f, 0.8f)); });
            Add("clover", 0.9f, 0.9f, k => { for (int i = 0; i < 6; i++) { float x = k.R(-0.35f, 0.35f), z = k.R(-0.35f, 0.35f); k.Post(Leaf, x, -0.02f, z, 0.03f, 0.11f, 0.08f, 5); } });
        }

        /// <summary>One thin leaning blade: two triangles, seen from both sides.</summary>
        static void Blade(PropBuilder k, Swatch s, float x, float z, float turn, float half, float h, float lean)
        {
            Vector3 side = V(-Mathf.Sin(turn), 0, Mathf.Cos(turn)) * half, foot = V(x, -0.04f, z), tip = foot + V(Mathf.Cos(turn) * lean, h, Mathf.Sin(turn) * lean), n = Vector3.Cross(side, tip - foot);
            k.Tri(s, foot - side, foot + side, tip, foot - n * 4f); k.Tri(s, foot - side, foot + side, tip, foot + n * 4f);
        }

        /// <summary>A fallen leaf or petal lying flat.</summary>
        static void Scrap(PropBuilder k, Swatch s, float x, float z, float r)
        {
            float a = k.R(0f, 6.28f), c = Mathf.Cos(a) * r, d = Mathf.Sin(a) * r;
            k.Face(s, V(x - c, 0.02f, z - d), V(x - d * 0.6f, 0.03f, z + c * 0.6f), V(x + c, 0.025f, z + d), V(x + d * 0.6f, 0.035f, z - c * 0.6f), V(x, -1f, z));
        }
    }
}
