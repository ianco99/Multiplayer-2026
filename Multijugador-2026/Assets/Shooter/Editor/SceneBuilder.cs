using Shooter.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shooter.Editor
{
    public static class SceneBuilder
    {
        public const string MENU_SCENE_PATH = "Assets/Scenes/Menu.unity";
        public const string ARENA_SCENE_PATH = "Assets/Scenes/Arena.unity";

        private const string SCENES_FOLDER = "Assets/Scenes";

        private static readonly Color menuBackground = new Color(0.05f, 0.06f, 0.09f);
        private static readonly Vector3 sunRotation = new Vector3(50f, -30f, 0f);

        [MenuItem("Shooter/Build Scenes", false, 11)]
        public static void BuildScenes()
        {
            if (!AssetDatabase.IsValidFolder(SCENES_FOLDER))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            BuildMenuScene();
            BuildArenaScene();

            EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(MENU_SCENE_PATH, true),
                new EditorBuildSettingsScene(ARENA_SCENE_PATH, true),
            };

            Debug.Log($"[Shooter] Scenes written: {MENU_SCENE_PATH}, {ARENA_SCENE_PATH}");
        }

        private static void BuildMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject cameraObject = new GameObject("Menu Camera");
            Camera menuCamera = cameraObject.AddComponent<Camera>();
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = menuBackground;

            GameObject root = new GameObject("Menu Gameplay");
            root.AddComponent<MenuGameplayView>();

            EditorSceneManager.SaveScene(scene, MENU_SCENE_PATH);
        }

        private static void BuildArenaScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject sunObject = new GameObject("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sunObject.transform.rotation = Quaternion.Euler(sunRotation);

            GameObject root = new GameObject("Arena Gameplay");
            root.AddComponent<ArenaGameplayView>();

            EditorSceneManager.SaveScene(scene, ARENA_SCENE_PATH);
        }
    }
}
