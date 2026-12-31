using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace GravityDebt.Hazards
{
    /// <summary>Rows of the shared sheet of painted tiles. Glowing ones go on the glow material.</summary>
    public enum Ink { Lead, Iron, Brass, Timber, Parchment, Leather, Cloth, Soot, Ember, Alarm, Mint, Gold, Sky, Violet }

    /// <summary>Colours, materials and cached meshes shared by every hazard. Nothing here belongs to one level.</summary>
    public static class HazardArt
    {
        public const int Shades = 4;
        const int Tile = 32;
        const int Inks = 14;

        static readonly Color[] Colours =
        {
            new Color(0.56f, 0.62f, 0.74f), new Color(0.36f, 0.4f, 0.5f), new Color(1f, 0.72f, 0.24f),
            new Color(0.7f, 0.44f, 0.23f), new Color(1f, 0.94f, 0.76f), new Color(0.72f, 0.25f, 0.2f),
            new Color(0.42f, 0.32f, 0.72f), new Color(0.2f, 0.18f, 0.25f), new Color(1f, 0.55f, 0.12f),
            new Color(1f, 0.16f, 0.1f), new Color(0.1f, 0.95f, 0.65f), new Color(1f, 0.82f, 0.15f),
            new Color(0.15f, 0.75f, 1f), new Color(0.72f, 0.35f, 1f)
        };

        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<int, Material> Matte = new Dictionary<int, Material>();
        static Texture2D strip;
        static Material glow, spark, dust;

        public static bool Glows(Ink ink) => ink >= Ink.Ember;
        public static Color ColourOf(Ink ink) => Colours[(int)ink];

        /// <summary>A place (0..1 each way) on one of a colour's painted tiles, kept off the neighbouring tiles.</summary>
        public static Vector2 Uv(Ink ink, int shade, float x, float y) =>
            new Vector2((shade + Mathf.Lerp(0.05f, 0.95f, x)) / Shades, ((int)ink + Mathf.Lerp(0.05f, 0.95f, y)) / Inks);

        public static bool TryMesh(string key, out Mesh mesh) => Meshes.TryGetValue(key, out mesh) && mesh != null;
        public static void Keep(string key, Mesh mesh) => Meshes[key] = mesh;

        /// <summary>A light wash over the matte colours, so collectors look at home in a biome.</summary>
        public static Color Tint(RideKind ride, string biome)
        {
            var random = new HazardRandom(HazardRandom.Hash(biome));
            Color place = Color.HSVToRGB(random.Value(), 0.55f, 1f);
            Color ground = ride == RideKind.Snow ? new Color(0.8f, 0.93f, 1f)
                : ride == RideKind.Sand ? new Color(1f, 0.9f, 0.7f) : Color.white;
            return ground * Color.Lerp(Color.white, place, 0.14f);
        }

        public static Material MatteFor(Color tint)
        {
            Color32 c = tint;
            int key = c.r << 16 | c.g << 8 | c.b;
            if (Matte.TryGetValue(key, out var found) && found != null) return found;
            return Matte[key] = Lit("Hazard matte", tint);
        }

        public static Material Glow
        {
            get
            {
                if (glow != null) return glow;
                glow = Lit("Hazard glow", new Color(1.45f, 1.45f, 1.45f));
                if (glow.HasProperty("_NearFade")) glow.SetFloat("_NearFade", 2.3f);     // booster rings
                if (glow.HasProperty("_EmissionColor"))
                {
                    glow.EnableKeyword("_EMISSION");
                    glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                    if (glow.HasProperty("_EmissionMap")) glow.SetTexture("_EmissionMap", Strip);
                    glow.SetColor("_EmissionColor", Color.white * 0.06f);
                }
                return glow;
            }
        }

        public static Material Spark
        {
            get
            {
                if (spark != null) return spark;
                var shader = Shader.Find("Sprites/Default");
                spark = shader != null
                    ? new Material(shader) { name = "Hazard spark", hideFlags = HideFlags.DontSave }
                    : Lit("Hazard spark", Color.white);
                return spark;
            }
        }

        /// <summary>Lit and solid, so dust sits in the scene like everything else.</summary>
        public static Material Dust
        {
            get
            {
                if (dust != null) return dust;
                dust = Lit("Hazard dust", new Color(0.9f, 0.84f, 0.74f));
                foreach (string p in new[] { "_MainTex", "_BaseMap" }) if (dust.HasProperty(p)) dust.SetTexture(p, null);
                return dust;
            }
        }

        static Texture2D Strip
        {
            get
            {
                if (strip != null) return strip;
                strip = new Texture2D(Shades * Tile, Inks * Tile, TextureFormat.RGBA32, 3, false)
                { name = "Hazard colours", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                var pixels = new Color32[Shades * Tile * Inks * Tile];
                for (int y = 0; y < Inks * Tile; y++)
                    for (int x = 0; x < Shades * Tile; x++)
                    {
                        int shade = x / Tile;
                        Color c = Colours[y / Tile] * (Mathf.Lerp(0.88f, 1.08f, shade / (Shades - 1f)) * Paint((Ink)(y / Tile), shade, x % Tile, y % Tile));
                        c.a = 1f;
                        pixels[y * Shades * Tile + x] = c;
                    }
                strip.SetPixels32(pixels);
                strip.Apply(true, false);
                return strip;
            }
        }

        /// <summary>How light one pixel of a tile is: worn bright rims, with grain, sheen, rules or stitches inside.</summary>
        static float Paint(Ink ink, int shade, int x, int y)
        {
            float noise = Mathf.PerlinNoise(x * 0.23f + shade * 9f, y * 0.23f + (int)ink * 5f) - 0.5f;
            int rim = Mathf.Min(Mathf.Min(x, y), Mathf.Min(Tile - 1 - x, Tile - 1 - y));
            float light = 1f + (Glows(ink) ? 0.05f : 0.16f) * noise + 0.1f * (y / (Tile - 1f) - 0.5f);
            switch (ink)
            {
                case Ink.Timber:
                    // Three boards running along x.
                    int board = y * 3 / Tile, within = y * 3 % Tile;
                    light += 0.09f * ((board * 7 + shade * 3) % 3 - 1) + 0.28f * (Mathf.PerlinNoise(x * 0.07f + board * 7f, y * 0.9f + shade * 3f) - 0.5f);
                    if (within < 4 && y > 3) light *= 0.62f;
                    return light;
                case Ink.Iron:
                case Ink.Lead:
                    light += 0.12f * (Mathf.PerlinNoise(x * 0.9f + shade * 4f, y * 0.08f) - 0.5f);
                    if (ink == Ink.Iron && Rivet(x, y, out float bolt)) return light * bolt;
                    break;
                case Ink.Brass:
                    light += 0.2f * Mathf.Exp(-Mathf.Pow((x + y * 0.5f - 26f) / 5f, 2f));
                    break;
                case Ink.Parchment:
                    if (y % 6 == 3 && x > 5 && x < 26 - shade * 3) light *= 0.8f;
                    break;
                case Ink.Leather:
                    if (rim == 4 && (x + y) % 5 < 3) return 1.45f;
                    break;
                case Ink.Cloth:
                    light += (x + y) % 8 < 2 ? 0.1f : 0f;
                    break;
            }
            if (rim < 2 && !Glows(ink)) light *= 1.24f;
            else if (rim == 2 && !Glows(ink)) light *= 0.9f;
            return light;
        }

        static bool Rivet(int x, int y, out float light)
        {
            float dx = Mathf.Min(x, Tile - 1 - x) - 6f, dy = (y < Tile / 2 ? y : Tile - 1 - y) - 6f, far = dx * dx + dy * dy;
            light = far < 4f ? 1.4f : 0.7f;
            return far < 8f;
        }

        static Material Lit(string name, Color tint)
        {
            const string builtIn = "Standard", universal = "Gravity Debt/Facet";
            bool pipeline = GraphicsSettings.currentRenderPipeline != null;
            var shader = Shader.Find(pipeline ? universal : builtIn);
            if (shader == null) shader = Shader.Find(pipeline ? builtIn : universal);
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var m = new Material(shader) { name = name, hideFlags = HideFlags.DontSave };
            foreach (string p in new[] { "_MainTex", "_BaseMap" }) if (m.HasProperty(p)) m.SetTexture(p, Strip);
            foreach (string p in new[] { "_Color", "_BaseColor" }) if (m.HasProperty(p)) m.SetColor(p, tint);
            foreach (string p in new[] { "_Glossiness", "_Smoothness", "_Metallic" }) if (m.HasProperty(p)) m.SetFloat(p, 0f);
            return m;
        }
    }
}
