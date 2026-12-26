using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class WoodlandBuild
{
    const string Scene = "Assets/Woodland.unity";

    public static void Client() => Build(StandaloneBuildSubtarget.Player, "Client/Woodland");
    public static void PreviewClient() => Build(StandaloneBuildSubtarget.Player, "PreviewClient/Woodland");
    public static void Server() => Build(StandaloneBuildSubtarget.Server, "Server/WoodlandServer");
    public static void PreviewServer() => Build(StandaloneBuildSubtarget.Server, "PreviewServer/WoodlandServer");

    static void Build(StandaloneBuildSubtarget target, string path)
    {
        if (target == StandaloneBuildSubtarget.Player) PreviewBuild.PrepareFoliage();
        const string ground = "Assets/Resources/WoodlandGround.mat";
        if (!File.Exists(ground))
            AssetDatabase.CreateAsset(new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")),ground);
        const string settings = "Assets/Resources/WoodlandPanel.asset";
        if (!File.Exists(settings))
        {
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Woodland/Woodland.tss");
            AssetDatabase.CreateAsset(panel,settings);
        }
        if (!File.Exists(Scene))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            new GameObject("Woodland session").AddComponent<WoodlandSession>();
            if (!EditorSceneManager.SaveScene(scene,Scene)) throw new IOException(Scene);
        }
        AssetDatabase.SaveAssets();
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        string previous = PlayerSettings.productName;
        try
        {
            PlayerSettings.productName = "Nexus Woodland";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { Scene },
                locationPathName = $"Builds/Woodland/{path}.exe",
                target = BuildTarget.StandaloneWindows64,
                subtarget = (int)target
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception($"{target}: {report.summary.result}");
        }
        finally { PlayerSettings.productName = previous; }
    }
}
