using UnityEngine;
using UnityEngine.Rendering;

namespace GravityDebt.World
{
    /// <summary>
    /// Fog, ambient light, the sun, the sky and the weather. The sun and sky outlive a district on purpose: a rebuild
    /// changes the ones there are instead of adding more.
    /// </summary>
    public static class DistrictAtmosphere
    {
        const string SunName = "District Sun";
        static Light sun;
        static Biome current;
        static SkyRig sky;

        /// <summary>Light and fog. DistrictGenerator.Build already calls this.</summary>
        public static void Apply(Biome biome)
        {
            current = biome;
            var theme = biome.Theme;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = theme.Horizon;
            RenderSettings.fogDensity = theme.FogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            // Even a cave has to show its own colours, so the darkest themes are lifted.
            RenderSettings.ambientSkyColor = Lift(Color.Lerp(theme.Sky, Color.white, 0.34f), 0.52f);
            RenderSettings.ambientEquatorColor = Lift(Color.Lerp(theme.Horizon, theme.Sun, 0.25f) * 0.72f, 0.46f);
            RenderSettings.ambientGroundColor = Lift(theme.Masonry * 0.62f, 0.36f);

            var light = Sun();
            light.type = LightType.Directional;
            light.color = Color.Lerp(theme.Sun, new Color(1f, 0.9f, 0.7f), 0.3f);
            light.intensity = 1.6f;
            light.shadows = LightShadows.Soft;
            light.shadowResolution = LightShadowResolution.VeryHigh;
            light.shadowStrength = 0.78f;
            light.transform.rotation = Quaternion.Euler(theme.SunPitch, theme.SunYaw, 0f);
            RenderSettings.sun = light;
        }

        /// <summary>Sky, clouds and weather round this camera. Call after every Build.</summary>
        public static void ApplyTo(Camera camera, Biome biome)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = biome.Theme.Horizon;
            if (sky == null) sky = new GameObject("District Sky").AddComponent<SkyRig>();
            sky.Show(camera, biome);
        }

        // For callers that only know the depth: the biome of the latest Build stays in force.
        public static void Apply(int depth) { if (current != null) Apply(current); }
        public static void ApplyTo(Camera camera, int depth) { if (current != null) ApplyTo(camera, current); }

        static Color Lift(Color c, float least)
        {
            float missing = Mathf.Max(0f, least - c.maxColorComponent);
            return new Color(c.r + missing * 0.9f, c.g + missing * 0.92f, c.b + missing);
        }

        static Light Sun()
        {
            if (sun != null) return sun;
            sun = RenderSettings.sun;
            if (sun != null) return sun;
            foreach (string name in new[] { SunName, "Directional Light" })
            {
                var found = GameObject.Find(name);
                if (found != null && found.TryGetComponent(out sun)) return sun;
            }
            sun = new GameObject(SunName).AddComponent<Light>();
            return sun;
        }
    }
}
