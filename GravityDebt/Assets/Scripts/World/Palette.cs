using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace GravityDebt.World
{
    public enum Surface { Ground, Edge, Ramp, Accent, Rail, Masonry, Water, Coin, Gate, Timber, Glass, Glow, Land, Pool }

    /// <summary>One place's colours and light.</summary>
    public sealed class Theme
    {
        public readonly string Name;
        public readonly Color Sky, Horizon, Sun, Ground, Edge, Ramp, Accent, Masonry, Water;
        public readonly float SunPitch, SunYaw, FogDensity;
        /// <summary>Shows where the ground is worn. Set by the catalogue from the biome's kit.</summary>
        internal Color Worn = new Color(0.55f, 0.43f, 0.31f);
        internal int WornPattern = 11;
        /// <summary>Pattern of the riding ground; 0 lets its colour decide.</summary>
        internal int GroundPattern;

        public Theme(string name, string sky, string horizon, string sun, string ground, string edge, string ramp,
            string accent, string masonry, string water, float sunPitch, float sunYaw, float fogDensity)
        {
            Name = name;
            Sky = Hex(sky); Horizon = Hex(horizon); Sun = Hex(sun); Ground = Hex(ground); Edge = Hex(edge);
            Ramp = Hex(ramp); Accent = Hex(accent); Masonry = Hex(masonry); Water = Hex(water);
            SunPitch = sunPitch; SunYaw = sunYaw; FogDensity = fogDensity;
        }

        static Color Hex(string hex)
        {
            int n = int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Color((n >> 16 & 255) / 255f, (n >> 8 & 255) / 255f, (n & 255) / 255f);
        }
    }

    /// <summary>One shared material per theme and surface.</summary>
    public static class Palette
    {
        static readonly Dictionary<(Theme, Surface), Material> Cache = new Dictionary<(Theme, Surface), Material>();
        static Texture2D tintStrip;

        /// <summary>
        /// Glow (0..1) lights up accents, and only counts the first time a theme's surface is asked for.
        /// </summary>
        public static Material MaterialFor(Theme theme, Surface surface, float glow = 0f)
        {
            if (Cache.TryGetValue((theme, surface), out var cached) && cached != null) return cached;

            Color colour = ColourOf(theme, surface);
            var material = new Material(FindShader()) { name = theme.Name + " " + surface, hideFlags = HideFlags.DontSave };
            Set(material, "_Color", colour);
            Vector3 detail = DetailOf(theme, surface);
            Set(material, "_Pattern", detail.x);
            Set(material, "_Scale", detail.y);
            Set(material, "_Strength", detail.z);
            if (surface == Surface.Rail || surface == Surface.Coin || surface == Surface.Gate) Set(material, "_NearFade", 2.3f);
            // Very dark ground would hide what lies on it.
            if (surface == Surface.Ground || surface == Surface.Ramp || surface == Surface.Edge || surface == Surface.Masonry)
                colour *= Mathf.Lerp(2f, 1f, Mathf.InverseLerp(0.15f, 0.62f, colour.maxColorComponent));
            Set(material, "_BaseColor", colour);
            Set(material, "_Second", theme.Worn);
            Set(material, "_SecondPattern", theme.WornPattern);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", TintStrip());
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", TintStrip());
            float gloss = surface == Surface.Water || surface == Surface.Glass ? 0.8f
                : surface == Surface.Rail || surface == Surface.Coin ? 0.55f : 0.03f;
            Set(material, "_Glossiness", gloss);
            Set(material, "_Smoothness", gloss);
            Set(material, "_Metallic", surface == Surface.Rail ? 0.35f : 0f);

            float shine = surface == Surface.Glow ? 0.9f
                : surface == Surface.Coin ? 0.16f : surface == Surface.Gate ? 0.45f
                : surface == Surface.Accent ? 0.7f * glow : surface == Surface.Rail || surface == Surface.Glass ? 0.25f * glow : 0f;
            if (shine > 0f && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                material.SetColor("_EmissionColor", colour * shine);
            }
            Cache[(theme, surface)] = material;
            return material;
        }

        /// <summary>The land beside the track and its water. Land colours are in its mesh, so its own is white.</summary>
        internal static Material LandFor(Biome biome, bool wet)
        {
            var theme = biome.Theme;
            var surface = wet ? Surface.Pool : Surface.Land;
            if (Cache.TryGetValue((theme, surface), out var cached) && cached != null) return cached;
            var kit = Kits.Of(biome);
            var material = MaterialFor(theme, surface);
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", null);
            Set(material, "_BaseColor", wet ? theme.Water : Color.white);
            Set(material, "_Pattern", wet ? 7f : kit.VergePattern);
            Set(material, "_Scale", wet ? 1.4f : kit.VergePattern == 3 ? 0.24f : 1.3f);
            Set(material, "_Second", kit.Second);
            Set(material, "_SecondPattern", kit.SecondPattern);
            if (wet && kit.PoolGlow > 0f) Set(material, "_EmissionColor", theme.Water * Mathf.Min(0.45f, kit.PoolGlow * 0.3f));
            if (wet) Set(material, "_Smoothness", 0.72f);
            return material;
        }

        /// <summary>Destroys the materials of every other theme. Call once nothing on screen uses them.</summary>
        public static void KeepOnly(Theme theme)
        {
            var old = new List<(Theme, Surface)>();
            foreach (var pair in Cache)
            {
                if (pair.Key.Item1 == theme) continue;
                old.Add(pair.Key);
                if (pair.Value == null) continue;
                if (Application.isPlaying) Object.Destroy(pair.Value);
                else Object.DestroyImmediate(pair.Value);
            }
            foreach (var key in old) Cache.Remove(key);
        }

        public static int CachedCount => Cache.Count;

        /// <summary>Pattern number, size in metres and strength for the Facet shader.</summary>
        static Vector3 DetailOf(Theme t, Surface surface)
        {
            switch (surface)
            {
                case Surface.Ground:
                    if (t.GroundPattern == 3) return new Vector3(3f, 0.24f, 0.9f);
                    if (t.GroundPattern == 14) return new Vector3(14f, 1.1f, 0.9f);
                    if (t.GroundPattern > 0) return new Vector3(t.GroundPattern, 1.3f, 1f);
                    Color.RGBToHSV(t.Ground, out float hue, out float colourful, out float bright);
                    if (hue > 0.17f && hue < 0.45f && colourful > 0.2f) return new Vector3(4f, 1.6f, 1f);           // grass
                    if (bright > 0.8f && colourful < 0.2f || hue < 0.17f && colourful > 0.28f) return new Vector3(5f, 1.4f, 1f);
                    return new Vector3(3f, 0.24f, 0.9f);                                                           // cobbles
                case Surface.Edge: return new Vector3(1f, 0.45f, 1f);
                case Surface.Ramp: return new Vector3(2f, 0.3f, 0.9f);
                case Surface.Masonry: return new Vector3(1f, 0.6f, 1f);
                case Surface.Timber: return new Vector3(2f, 0.24f, 1f);
                default: return Vector3.zero;
            }
        }

        public static Color ColourOf(Theme t, Surface surface)
        {
            switch (surface)
            {
                case Surface.Edge: return t.Edge;
                case Surface.Ramp: return t.Ramp;
                case Surface.Accent: return t.Accent;
                case Surface.Rail: return Color.Lerp(t.Accent, Color.white, 0.55f);     // must stand out on any ground
                case Surface.Masonry: return t.Masonry;
                case Surface.Water: return t.Water;
                case Surface.Coin: return new Color(1f, 0.68f, 0.13f);
                case Surface.Gate: return Color.Lerp(t.Accent, Color.white, 0.2f);
                case Surface.Timber: return Color.Lerp(new Color(0.55f, 0.37f, 0.22f), t.Edge, 0.22f);
                case Surface.Glass: return Color.Lerp(t.Water, Color.white, 0.35f);
                case Surface.Glow: return Color.Lerp(t.Accent, Color.white, 0.1f);
                default: return t.Ground;
            }
        }

        /// <summary>A row of near-white shades. Each facet's UV picks one, which works with any lit shader.</summary>
        static Texture2D TintStrip()
        {
            if (tintStrip != null) return tintStrip;
            const int n = MeshBuilder.Tints;
            tintStrip = new Texture2D(n, 1, TextureFormat.RGBA32, false)
            { name = "Facet Tints", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var pixels = new Color[n];
            for (int i = 0; i < n; i++)
            {
                float k = i / (n - 1f), light = Mathf.Lerp(0.76f, 1f, k);
                // Dark facets lean cool, light ones warm.
                pixels[i] = new Color(light, light * 0.99f, light * Mathf.Lerp(1.03f, 0.95f, k), 1f);
            }
            tintStrip.SetPixels(pixels);
            tintStrip.Apply(false, true);
            return tintStrip;
        }

        static Shader FindShader()
        {
            const string builtIn = "Standard", universal = "Gravity Debt/Facet";
            // Standard can be found in a URP project too, but would draw pink there.
            bool pipeline = GraphicsSettings.currentRenderPipeline != null;
            var shader = Shader.Find(pipeline ? universal : builtIn);
            if (shader == null) shader = Shader.Find(pipeline ? builtIn : universal);
            return shader != null ? shader : Shader.Find("Sprites/Default");
        }

        static void Set(Material m, string property, Color value) { if (m.HasProperty(property)) m.SetColor(property, value); }
        static void Set(Material m, string property, float value) { if (m.HasProperty(property)) m.SetFloat(property, value); }
    }
}
