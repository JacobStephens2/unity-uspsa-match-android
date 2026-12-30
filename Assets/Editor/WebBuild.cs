using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Packages the browser version into Builds/Web.
/// Headless: -buildTarget WebGL -executeMethod WebBuild.Build
/// </summary>
public static class WebBuild
{
    [MenuItem("Tools/Shooter/Build Web")]
    public static void Build()
    {
        SceneBuilder.BuildAll(); // so the build always matches source

        PlayerSettings.productName = "Practical Range";
        PlayerSettings.runInBackground = true;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; // the web server compresses
        PlayerSettings.WebGL.template = "PROJECT:Range"; // Assets/WebGLTemplates/Range
        PlayerSettings.WebGL.nameFilesAsHashes = true; // so browsers can cache each build for good

        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowDistance = 45f; // the whole bay
        }

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity", "Assets/Scenes/Stage2.unity" },
            locationPathName = Path.Combine("Builds", "Web"),
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
        });
        Debug.Log($"WebBuild: {report.summary.result} errors={report.summary.totalErrors} time={report.summary.totalTime}");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
