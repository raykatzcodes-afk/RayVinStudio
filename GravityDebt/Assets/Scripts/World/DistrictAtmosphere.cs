using UnityEngine;
using UnityEngine.Rendering;

namespace GravityDebt.World
{
    /// <summary>
    /// Fog, ambient light and the sun. The sun outlives a district on purpose: a rebuild retints the one light
    /// instead of adding another.
    /// </summary>
    public static class DistrictAtmosphere
    {
        const string SunName = "District Sun";
        static Light sun;

        public static void Apply(int depth)
        {
            var theme = Palette.ForDepth(depth);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = theme.Horizon;
            RenderSettings.fogDensity = theme.FogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(theme.Sky, Color.white, 0.25f);
            RenderSettings.ambientEquatorColor = theme.Horizon * 0.65f;
            RenderSettings.ambientGroundColor = theme.Masonry * 0.6f;

            var light = Sun();
            light.type = LightType.Directional;
            light.color = theme.Sun;
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.75f;
            light.transform.rotation = Quaternion.Euler(theme.SunPitch, theme.SunYaw, 0f);
            RenderSettings.sun = light;
        }

        /// <summary>Clears the camera to the fog colour, so distant masonry fades into the sky instead of cutting out.</summary>
        public static void ApplyTo(Camera camera, int depth)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.ForDepth(depth).Horizon;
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
