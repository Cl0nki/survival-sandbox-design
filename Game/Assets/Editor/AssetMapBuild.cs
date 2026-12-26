using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AssetMapBuild
{
    const string ScenePath = "Assets/AssetMap.unity";

    [MenuItem("Sandbox/Prepare asset map")]
    public static void Prepare()
    {
        PreviewBuild.Prepare();
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var root = new GameObject("Asset map");
            root.AddComponent<AssetMap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        AssetDatabase.SaveAssets();
    }

    public static void Build()
    {
        Prepare();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/AssetMap/AssetMap.exe",
            target = BuildTarget.StandaloneWindows64,
            subtarget = (int)StandaloneBuildSubtarget.Player
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Asset map build: " + report.summary.result);
    }
}
