using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace GravityDebt.Hazards
{
    /// <summary>Rows of the shared colour strip. Glowing ones go on the glow material.</summary>
    public enum Ink { Lead, Iron, Brass, Timber, Parchment, Leather, Cloth, Soot, Ember, Alarm, Mint, Gold, Sky, Violet }

    /// <summary>Colours, materials and cached meshes shared by every hazard. Nothing here belongs to one level.</summary>
    public static class HazardArt
    {
        public const int Shades = 8;
        const int Inks = 14;

        static readonly Color[] Colours =
        {
            new Color(0.42f, 0.45f, 0.52f), new Color(0.27f, 0.29f, 0.34f), new Color(0.85f, 0.62f, 0.24f),
            new Color(0.52f, 0.34f, 0.2f), new Color(0.94f, 0.87f, 0.68f), new Color(0.5f, 0.2f, 0.16f),
            new Color(0.3f, 0.24f, 0.5f), new Color(0.12f, 0.11f, 0.14f), new Color(1f, 0.55f, 0.12f),
            new Color(1f, 0.16f, 0.1f), new Color(0.1f, 0.95f, 0.65f), new Color(1f, 0.82f, 0.15f),
            new Color(0.15f, 0.75f, 1f), new Color(0.72f, 0.35f, 1f)
        };

        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<int, Material> Matte = new Dictionary<int, Material>();
        static Texture2D strip;
        static Material glow, spark;

        public static bool Glows(Ink ink) => ink >= Ink.Ember;
        public static Color ColourOf(Ink ink) => Colours[(int)ink];

        /// <summary>Texture spot for one facet's shade of a colour.</summary>
        public static Vector2 Uv(Ink ink, int shade) => new Vector2((shade + 0.5f) / Shades, ((int)ink + 0.5f) / Inks);

        public static bool TryMesh(string key, out Mesh mesh) => Meshes.TryGetValue(key, out mesh) && mesh != null;
        public static void Keep(string key, Mesh mesh) => Meshes[key] = mesh;

        /// <summary>A light wash over the matte colours, so collectors look at home in a biome.</summary>
        public static Color Tint(RideKind ride, string biome)
        {
            var random = new HazardRandom(HazardRandom.Hash(biome));
            Color place = Color.HSVToRGB(random.Value(), 0.55f, 1f);
            Color ground = ride == RideKind.Snow ? new Color(0.8f, 0.93f, 1f)
                : ride == RideKind.Sand ? new Color(1f, 0.9f, 0.7f) : Color.white;
            return ground * Color.Lerp(Color.white, place, 0.3f);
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
                glow = Lit("Hazard glow", Color.white);
                if (glow.HasProperty("_EmissionColor"))
                {
                    glow.EnableKeyword("_EMISSION");
                    glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                    if (glow.HasProperty("_EmissionMap")) glow.SetTexture("_EmissionMap", Strip);
                    glow.SetColor("_EmissionColor", Color.white * 0.75f);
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

        static Texture2D Strip
        {
            get
            {
                if (strip != null) return strip;
                strip = new Texture2D(Shades, Inks, TextureFormat.RGBA32, false)
                { name = "Hazard colours", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                for (int y = 0; y < Inks; y++)
                    for (int x = 0; x < Shades; x++)
                    {
                        Color c = Colours[y] * Mathf.Lerp(0.82f, 1.14f, x / (Shades - 1f));
                        c.a = 1f;
                        strip.SetPixel(x, y, c);
                    }
                strip.Apply(false, false);
                return strip;
            }
        }

        static Material Lit(string name, Color tint)
        {
            const string builtIn = "Standard", universal = "Universal Render Pipeline/Lit";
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
