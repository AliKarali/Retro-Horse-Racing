#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HorseRacer.EditorTools
{
    /// <summary>
    /// On first import, creates Assets/Scenes/Main.unity containing the game object,
    /// opens it and adds it to the build settings. Just press Play afterwards.
    /// </summary>
    [InitializeOnLoad]
    static class HorseRacerSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        static HorseRacerSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ScenePath)) return;
            CreateScene();
        }

        [MenuItem("HorsePower/Create Main Scene")]
        static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject("HorsePower").AddComponent<RaceGame>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.Refresh();
            Debug.Log("HorsePower: created " + ScenePath + " — press Play to race!");
        }
    }
}
#endif
