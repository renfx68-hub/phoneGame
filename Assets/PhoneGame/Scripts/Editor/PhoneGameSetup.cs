#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PhoneGame.Editor
{
    /// <summary>One-click Unity Editor helpers for scene creation and mobile build settings.</summary>
    public static class PhoneGameSetup
    {
        const string ScenePath = "Assets/PhoneGame/Scenes/Main.unity";

        [MenuItem("PhoneGame/1. Create Main Scene & Configure Mobile")]
        public static void CreateMainSceneAndConfigure()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            PlayerSettings.productName = "PhoneGame Open World";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            AssetDatabase.Refresh();
            Debug.Log("[PhoneGame] 已创建主场景并配置横屏与 Build Settings，直接点击 Play 即可运行！");
        }

        [MenuItem("PhoneGame/2. Clear Local Save File")]
        public static void ClearSave()
        {
            SaveSystem.Delete();
            Debug.Log("[PhoneGame] 已清除本地存档: " + SaveSystem.FilePath);
        }
    }
}
#endif
