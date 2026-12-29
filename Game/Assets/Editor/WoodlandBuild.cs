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
    public static void PreviewCheck() => Build(StandaloneBuildSubtarget.Player, "PreviewCheck/Woodland");
    public static void Server() => Build(StandaloneBuildSubtarget.Server, "Server/WoodlandServer");
    public static void PreviewServer() => Build(StandaloneBuildSubtarget.Server, "PreviewServer/WoodlandServer");

    static void Build(StandaloneBuildSubtarget target, string path)
    {
        if (target == StandaloneBuildSubtarget.Player)
        {
            PreviewBuild.PrepareFoliage();
            foreach (var pack in YardGeometry.CatalogPacks)
                PreviewBuild.MakeReadable("Assets/Resources/Animpic/Survival/" + pack + ".fbx");
            PrepareBuildSurfaces();
        }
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
            if (target == StandaloneBuildSubtarget.Player)
            {
                string exe = Path.GetFullPath($"Builds/Woodland/{path}.exe");
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(exe),"build-stamp.txt"),
                    DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
            }
        }
        finally { PlayerSettings.productName = previous; }
    }

    static void PrepareBuildSurfaces()
    {
        PrepareAlbedo("Assets/Resources/Animpic/Survival/Wood.png", true);
        PrepareAlbedo("Assets/Resources/Animpic/Survival/Stone.png", false);
        PrepareAlbedo("Assets/Resources/Animpic/Survival/StoneFloor.png", false);
        PrepareAlbedo("Assets/Resources/Animpic/Survival/Furnace.png", false);
        PrepareNormal("Assets/Resources/Animpic/Survival/WoodN.png");
        PrepareNormal("Assets/Resources/Animpic/Survival/StoneN.png");
        PrepareNormal("Assets/Resources/Animpic/Survival/StoneFloorN.png");
    }

    static void PrepareAlbedo(string path, bool repeat)
    {
        if (!File.Exists(path)) return;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (!importer) return;
        var wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        bool dirty = importer.textureType != TextureImporterType.Default
            || importer.wrapMode != wrap
            || importer.sRGBTexture != true
            || importer.mipmapEnabled != true
            || importer.textureCompression != TextureImporterCompression.Uncompressed;
        if (!dirty) return;
        importer.textureType = TextureImporterType.Default;
        importer.wrapMode = wrap;
        importer.sRGBTexture = true;
        importer.mipmapEnabled = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    static void PrepareNormal(string path)
    {
        if (!File.Exists(path)) return;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (!importer) return;
        var wrap = path.Contains("Stone") && path.Contains("N.png") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        bool dirty = importer.textureType != TextureImporterType.NormalMap
            || importer.wrapMode != wrap
            || importer.sRGBTexture
            || importer.mipmapEnabled != true
            || importer.textureCompression != TextureImporterCompression.Uncompressed;
        if (!dirty) return;
        importer.textureType = TextureImporterType.NormalMap;
        importer.wrapMode = wrap;
        importer.sRGBTexture = false;
        importer.mipmapEnabled = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }
}
