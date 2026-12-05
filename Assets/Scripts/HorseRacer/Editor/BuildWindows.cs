#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HorseRacer.EditorTools
{
    /// <summary>
    /// Builds the Windows 64-bit player into Builds/Windows.
    /// Menu: HorsePower → Build Windows. Command line:
    ///   Unity.exe -batchmode -quit -projectPath . -executeMethod HorseRacer.EditorTools.BuildWindows.Build
    /// </summary>
    static class BuildWindows
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string MusicDir = "Assets/Resources/Music";
        const string OutDir = "Builds/Windows";

        [MenuItem("HorsePower/Build Windows")]
        public static void Build()
        {
            StreamMusic();

            if (Directory.Exists(OutDir)) Directory.Delete(OutDir, true);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutDir + "/" + PlayerSettings.productName + ".exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("HorsePower build: " + report.summary.result + " (" + report.summary.totalSize + " bytes)");
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>Long music tracks stream from disk instead of being decompressed into memory.</summary>
        static void StreamMusic()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { MusicDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;
                var s = importer.defaultSampleSettings;
                if (s.loadType == AudioClipLoadType.Streaming) continue;
                s.loadType = AudioClipLoadType.Streaming;
                importer.defaultSampleSettings = s;
                importer.SaveAndReimport();
            }
        }
    }
}
#endif
