using UnityEngine;
using UnityEditor;
using System.IO;

public class BuildScript
{
    const string BuildPath = "Builds/SoulKnight/SoulKnight.exe";

    [MenuItem("Build/Build Windows")]
    public static void Build()
    {
        string[] scenes = { "Assets/Scenes/MainScene.unity" };

        string directory = Path.GetDirectoryName(BuildPath);
        if (!Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = BuildPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        bool ok = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;

        if (ok)
        {
            Debug.Log("Build succeeded: " + BuildPath);
            Debug.Log("Build size: " + report.summary.totalSize + " bytes");
        }
        else
            Debug.LogError("Build failed: " + report.summary.result);

        // в batchmode (Build.bat) возвращаем код ошибки, чтобы батник понял результат
        if (Application.isBatchMode)
            EditorApplication.Exit(ok ? 0 : 1);
    }

    [MenuItem("Build/Build and Run")]
    public static void BuildAndRun()
    {
        Build();
        if (File.Exists(BuildPath))
            System.Diagnostics.Process.Start(Path.GetFullPath(BuildPath));
    }
}
