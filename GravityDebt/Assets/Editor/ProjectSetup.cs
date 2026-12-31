using System.IO;
using GravityDebt.App;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Makes the start scene and the project settings the game needs. Safe to run again.</summary>
public static class ProjectSetup
{
    public const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Gravity Debt/Set up project")]
    public static void Run()
    {
        PlayerSettings.productName = "Gravity Debt";
        PlayerSettings.companyName = "RayVinStudio";
        PlayerSettings.colorSpace = ColorSpace.Linear;

        var player = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        player.FindProperty("activeInputHandler").intValue = 1;   // the Input System package only
        player.ApplyModifiedPropertiesWithoutUndo();

        LookSetup.Run();

        // Found by name at runtime, so a build would strip them.
        foreach (string name in new[] { "Standard", "Sprites/Default" }) AlwaysInclude(name);

        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Game").AddComponent<GameApp>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Gravity Debt project set up");
    }

    /// <summary>For the command line: -executeMethod ProjectSetup.BuildWindows -buildTo folder. With -playtest it opens in the test park and has the F1 panel.</summary>
    public static void BuildWindows()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        int at = System.Array.IndexOf(args, "-buildTo");
        string folder = at >= 0 && at + 1 < args.Length ? args[at + 1] : "Builds/Latest";
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, folder + "/Gravity Debt.exe",
            BuildTarget.StandaloneWindows64,
            System.Array.IndexOf(args, "-playtest") >= 0 ? BuildOptions.Development : BuildOptions.None);
        Debug.Log("BUILD " + report.summary.result + ", errors " + report.summary.totalErrors);
        if (Application.isBatchMode)
            EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }

    static void AlwaysInclude(string shaderName)
    {
        var shader = Shader.Find(shaderName);
        if (shader == null) { Debug.LogError("Missing shader " + shaderName); return; }
        var graphics = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        var list = graphics.FindProperty("m_AlwaysIncludedShaders");
        for (int i = 0; i < list.arraySize; i++)
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
        graphics.ApplyModifiedPropertiesWithoutUndo();
    }
}
