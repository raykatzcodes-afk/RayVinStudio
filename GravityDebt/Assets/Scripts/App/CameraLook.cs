using GravityDebt.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GravityDebt.App
{
    /// <summary>Lens and colour: a bright, punchy skate-video picture with a slightly bulging wide lens.</summary>
    public static class CameraLook
    {
        public static void Attach(Camera camera)
        {
            camera.allowHDR = true;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var volume = camera.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            var p = volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            p.Add<Tonemapping>(true).mode.value = TonemappingMode.Neutral;
            var colour = p.Add<ColorAdjustments>(true);
            colour.postExposure.value = 0.25f;
            colour.contrast.value = 16f;
            colour.saturation.value = 14f;
            var bloom = p.Add<Bloom>(true);
            bloom.threshold.value = 1.05f;
            bloom.intensity.value = 0.45f;
            bloom.scatter.value = 0.6f;
            var bulge = p.Add<LensDistortion>(true);
            bulge.intensity.value = -0.22f;
            bulge.scale.value = 1.04f;
            var dark = p.Add<Vignette>(true);
            dark.intensity.value = 0.28f;
            dark.smoothness.value = 0.5f;
        }
    }
}
