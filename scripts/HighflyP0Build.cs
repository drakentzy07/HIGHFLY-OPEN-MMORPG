using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class HighflyP0Build
{
    public static void Build()
    {
        const string demo = "Assets/OpenMMORPG/Demo/";
        var names = new[] {"00Init-Singleplayer", "01Home-Singleplayer", "DemoMap", "DemoDungeon", "00Init", "01Home"};
        var scenes = Array.ConvertAll(names, n => demo + "Scenes/" + n + ".unity");
        foreach (var scene in scenes)
            if (!File.Exists(scene)) throw new BuildFailedException("Missing original scene: " + scene);
        EditorBuildSettings.scenes = Array.ConvertAll(scenes, s => new EditorBuildSettingsScene(s, true));
        var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(demo + "Settings/DemoURP.asset");
        var low = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(demo + "Settings/DemoURP_Low.asset");
        if (pipeline == null || low == null) throw new BuildFailedException("Original URP assets unavailable");
        GraphicsSettings.defaultRenderPipeline = pipeline;
        var originalLevel = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = i < QualitySettings.names.Length / 2 ? low : pipeline;
        }
        QualitySettings.SetQualityLevel(originalLevel, false);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.productName = "HIGHFLY OPEN MMORPG P0";
        var target = EditorUserBuildSettings.activeBuildTarget;
        string output;
        if (target == BuildTarget.Android)
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.highfly.openmmorpg.p0");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.useCustomKeystore = false;
            EditorUserBuildSettings.buildAppBundle = false;
            output = "../build/Android/HIGHFLY-OPEN-P0.apk";
        }
        else if (target == BuildTarget.WebGL)
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            output = "../build/WebGL";
        }
        else throw new BuildFailedException("Unexpected build target: " + target);
        output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", output));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        AssetDatabase.SaveAssets();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = scenes, target = target, locationPathName = output, options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("P0 build failed: " + report.summary.result);
        Debug.Log("P0 build generated: " + output);
    }
}
