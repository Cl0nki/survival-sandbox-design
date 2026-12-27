using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class PreviewBuild
{
    const string ScenePath = "Assets/Yard.unity";

    [MenuItem("Sandbox/Prepare visual test")]
    public static void Prepare()
    {
        PlayerSettings.productName = "Nexus Yard";
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/YardPipeline.asset");
        if (!pipeline)
        {
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, "Assets/YardRenderer.asset");
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = 105;
            var settings = new SerializedObject(pipeline);
            settings.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;
            settings.FindProperty("m_SoftShadowsSupported").boolValue = true;
            settings.FindProperty("m_SoftShadowQuality").intValue = 3;
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(pipeline, "Assets/YardPipeline.asset");
        }
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
        if (!File.Exists("Assets/Resources/YardFlame.mat"))
            AssetDatabase.CreateAsset(new Material(Shader.Find("Universal Render Pipeline/Unlit")),
                "Assets/Resources/YardFlame.mat");
        const string surfacePath = "Assets/Resources/YardSurface.mat";
        if (!File.Exists(surfacePath))
        {
            var surface = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            surface.SetFloat("_Smoothness", .17f);
            AssetDatabase.CreateAsset(surface, surfacePath);
        }
        // Keep the stock Lit alpha-test variant in the player for the leaf cards.
        const string leavesPath = "Assets/Resources/YardLeaves.mat";
        if (!File.Exists(leavesPath))
        {
            var leaves = new Material(AssetDatabase.LoadAssetAtPath<Material>(surfacePath)) { enableInstancing = true };
            leaves.SetFloat("_AlphaClip", 1);
            leaves.SetFloat("_Cutoff", .35f);
            leaves.SetFloat("_Smoothness", 0);
            leaves.SetFloat("_Cull", 0);
            leaves.EnableKeyword("_ALPHATEST_ON");
            leaves.SetOverrideTag("RenderType", "TransparentCutout");
            leaves.renderQueue = (int)RenderQueue.AlphaTest;
            AssetDatabase.CreateAsset(leaves, leavesPath);
        }
        MakeReadable("Assets/Resources/Animpic/Props.fbx");
        MakeReadable("Assets/Resources/Animpic/Nature/Nature.fbx");
        foreach (var pack in YardGeometry.CatalogPacks)
            MakeReadable("Assets/Resources/Animpic/Survival/" + pack + ".fbx");
        PrepareFoliage();
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var root = new GameObject("Yard | visual test");
            root.AddComponent<YardPreview>();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }

    internal static void PrepareFoliage()
    {
        foreach (var texture in new[]
        {
            "Assets/Resources/Animpic/Nature/Pine.png",
            "Assets/Resources/Animpic/Nature/Fir.png",
            "Assets/Resources/Animpic/Nature/Birch_green.png",
            "Assets/Resources/Animpic/Nature/Oak_green.png",
            "Assets/Resources/Animpic/Nature/Fern_1.png",
            "Assets/Resources/Animpic/Nature/Fern_2.png",
            "Assets/Resources/Animpic/Nature/Wild_Flower_01.png",
            "Assets/Resources/Animpic/Nature/Bush_leafs_1.png",
            "Assets/Resources/Animpic/Nature/Raspberry.png",
            "Assets/Resources/Animpic/Nature/grass_short.png"
        })
            KeepAlpha(texture);
    }

    internal static void MakeReadable(string path)
    {
        if (!File.Exists(path)) return;
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        if (importer && !importer.isReadable)
        {
            importer.isReadable = true; // Mesh.CombineMeshes on the player.
            importer.SaveAndReimport();
        }
    }

    static void KeepAlpha(string path)
    {
        if (!File.Exists(path)) return;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (!importer) return;
        bool dirty = !importer.alphaIsTransparency
            || importer.alphaSource != TextureImporterAlphaSource.FromInput
            || !importer.mipMapsPreserveCoverage
            || Mathf.Abs(importer.alphaTestReferenceValue - .35f) > .001f;
        if (!dirty) return;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.mipMapsPreserveCoverage = true;
        importer.alphaTestReferenceValue = .35f;
        importer.SaveAndReimport();
    }

    public static void Build()
    {
        Prepare();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/Windows/NexusYard.exe",
            target = BuildTarget.StandaloneWindows64,
            subtarget = (int)StandaloneBuildSubtarget.Player
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Windows build: " + report.summary.result);
    }
}
