using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Creates the render pipeline settings the game's look needs.</summary>
public static class LookSetup
{
    const string Folder = "Assets/Look/";

    public static void Run()
    {
        string rendererPath = Folder + "Renderer.asset", pipelinePath = Folder + "Pipeline.asset";
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
        if (renderer == null)
        {
            renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            AssetDatabase.CreateAsset(renderer, rendererPath);
            AddContactShadows(renderer);
        }
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
        if (pipeline == null)
        {
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, pipelinePath);
        }
        pipeline.supportsHDR = true;
        pipeline.shadowDistance = 90f;
        pipeline.shadowCascadeCount = 4;
        var o = new SerializedObject(pipeline);
        o.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;
        o.FindProperty("m_SoftShadowsSupported").boolValue = true;
        o.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(pipeline);
        GraphicsSettings.defaultRenderPipeline = pipeline;
        int level = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = pipeline;
        }
        QualitySettings.SetQualityLevel(level, false);

        // A material in Resources keeps the shader in builds.
        const string keep = "Assets/Resources/Facet.mat";
        Directory.CreateDirectory("Assets/Resources");
        if (AssetDatabase.LoadAssetAtPath<Material>(keep) == null)
            AssetDatabase.CreateAsset(new Material(Shader.Find("Gravity Debt/Facet")), keep);
        AssetDatabase.SaveAssets();
    }

    static void AddContactShadows(UniversalRendererData renderer)
    {
        // The feature's class is not public in every version.
        var type = typeof(UniversalRendererData).Assembly.GetTypes().First(t => t.Name == "ScreenSpaceAmbientOcclusion" && typeof(ScriptableRendererFeature).IsAssignableFrom(t));
        var feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type);
        feature.name = "Contact shadows";
        AssetDatabase.AddObjectToAsset(feature, renderer);
        var f = new SerializedObject(feature);
        void Float(string name, float v) { var p = f.FindProperty("m_Settings." + name); if (p != null) p.floatValue = v; else Debug.LogWarning("LOOK no " + name); }
        Float("Intensity", 2.2f); Float("Radius", 0.45f); Float("DirectLightingStrength", 0.35f); Float("Falloff", 120f);
        f.ApplyModifiedPropertiesWithoutUndo();
        var r = new SerializedObject(renderer);
        var list = r.FindProperty("m_RendererFeatures");
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long id);
        var map = r.FindProperty("m_RendererFeatureMap");
        map.arraySize++;
        map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
        r.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(renderer);
    }
}
