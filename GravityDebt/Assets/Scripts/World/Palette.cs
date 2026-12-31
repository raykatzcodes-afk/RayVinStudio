using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GravityDebt.World
{
    public enum Surface { Ground, Edge, Ramp, Accent, Rail, Masonry, Water, Coin, Gate }

    /// <summary>One depth's colours and light. Dusk deepens as the run goes on.</summary>
    public sealed class Theme
    {
        public readonly string Name;
        public readonly Color Sky, Horizon, Sun, Ground, Edge, Ramp, Accent, Masonry, Water;
        public readonly float SunPitch, SunYaw, FogDensity;

        public Theme(string name, string sky, string horizon, string sun, string ground, string edge, string ramp,
            string accent, string masonry, string water, float sunPitch, float sunYaw, float fogDensity)
        {
            Name = name;
            Sky = Hex(sky); Horizon = Hex(horizon); Sun = Hex(sun); Ground = Hex(ground); Edge = Hex(edge);
            Ramp = Hex(ramp); Accent = Hex(accent); Masonry = Hex(masonry); Water = Hex(water);
            SunPitch = sunPitch; SunYaw = sunYaw; FogDensity = fogDensity;
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.magenta;
    }

    /// <summary>Themes by depth, and one shared material per theme and surface.</summary>
    public static class Palette
    {
        static readonly Theme[] Themes =
        {
            new Theme("Apricot Hour",  "8c6a8e", "f2b38a", "ffd3a1", "8d8290", "d9b8a0", "a5748a", "f27f5c", "6f6379", "4f7f94", 38f, -35f, 0.0045f),
            new Theme("Rose Slate",    "74618f", "e89a94", "ffc2a0", "7d7a8e", "d3a5a2", "8a6a93", "ff8a6b", "645d78", "487a92", 34f, -20f, 0.0050f),
            new Theme("Copper Haze",   "7a5570", "dd8a63", "ffb274", "84706f", "d79e73", "9a5f5e", "38b0a4", "665058", "3f7c86", 30f, 25f, 0.0055f),
            new Theme("Plum Lantern",  "523f78", "c76f8f", "ff9f8c", "6a6284", "b98aa8", "7a4f8c", "ffc04d", "4f4570", "3d6c94", 28f, 40f, 0.0055f),
            new Theme("Teal Ember",    "2f5068", "d68468", "ffab7d", "566c78", "a9b0a4", "3f7580", "ff7a4a", "405662", "2f8a92", 26f, -50f, 0.0060f),
            new Theme("Violet Tide",   "3a3270", "a767b0", "e6a0ff", "585483", "9f8cc4", "604a9c", "5fe0c8", "423c6b", "3b62a8", 26f, 60f, 0.0060f),
            new Theme("Last Ochre",    "33324f", "b87848", "ffb765", "55525f", "b59468", "76553f", "e8508a", "3f3d50", "2f5f7c", 24f, -65f, 0.0065f),
            new Theme("Owed Night",    "1b2148", "6f5aa0", "b7b4ff", "444a70", "8186b8", "4a4488", "ffb03a", "2d3158", "2a5f9e", 32f, 15f, 0.0065f)
        };

        static readonly Dictionary<int, Material> Cache = new Dictionary<int, Material>();

        public static Theme ForDepth(int depth) => Themes[Index(depth)];
        static int Index(int depth) => Mathf.Clamp(depth, 1, Themes.Length) - 1;

        public static Material MaterialFor(int depth, Surface surface)
        {
            int key = Index(depth) * 100 + (int)surface;
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            var theme = ForDepth(depth);
            Color colour = ColourOf(theme, surface);
            var material = new Material(FindShader()) { name = theme.Name + " " + surface, hideFlags = HideFlags.DontSave };
            Set(material, "_Color", colour);
            Set(material, "_BaseColor", colour);
            float gloss = surface == Surface.Water ? 0.85f : surface == Surface.Rail || surface == Surface.Coin ? 0.6f : 0.08f;
            Set(material, "_Glossiness", gloss);
            Set(material, "_Smoothness", gloss);
            Set(material, "_Metallic", surface == Surface.Rail ? 0.5f : 0f);
            if ((surface == Surface.Coin || surface == Surface.Gate) && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                material.SetColor("_EmissionColor", colour * 0.6f);
            }
            Cache[key] = material;
            return material;
        }

        static Color ColourOf(Theme t, Surface surface)
        {
            switch (surface)
            {
                case Surface.Edge: return t.Edge;
                case Surface.Ramp: return t.Ramp;
                case Surface.Accent: return t.Accent;
                case Surface.Rail: return Color.Lerp(t.Horizon, Color.white, 0.35f);
                case Surface.Masonry: return t.Masonry;
                case Surface.Water: return t.Water;
                case Surface.Coin: return new Color(1f, 0.8f, 0.3f);
                case Surface.Gate: return Color.Lerp(t.Accent, Color.white, 0.2f);
                default: return t.Ground;
            }
        }

        static Shader FindShader()
        {
            const string builtIn = "Standard", universal = "Universal Render Pipeline/Lit";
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
