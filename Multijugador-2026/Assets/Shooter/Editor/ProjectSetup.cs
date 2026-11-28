using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Shooter.Editor
{
    public static class ProjectSetup
    {
        private const string PRODUCT_NAME = "NetBanana Arena";
        private const string COMPANY_NAME = "ianco99";
        private const string STEAM_API_PATH = "Assets/Plugins/x86_64/steam_api64.dll";
        private const string CPU_KEY = "CPU";
        private const string OS_KEY = "OS";
        private const string X86_64_VALUE = "x86_64";
        private const string WINDOWS_VALUE = "Windows";

        [MenuItem("Shooter/Configure Project", false, 0)]
        public static void ConfigureProject()
        {
            PlayerSettings.productName = PRODUCT_NAME;
            PlayerSettings.companyName = COMPANY_NAME;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Server, ScriptingImplementation.Mono2x);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Disabled);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Server, ManagedStrippingLevel.Disabled);
            ConfigureSteamPlugin();
            AssetDatabase.SaveAssets();
            Debug.Log("[Shooter] Project configured: product name, run in background, Mono, no stripping, Steam plugin");
        }

        [MenuItem("Shooter/Set Up Everything", false, 1)]
        public static void SetUpEverything()
        {
            ConfigureProject();
            PrefabBuilder.BuildPrefabs();
            SceneBuilder.BuildScenes();
        }

        public static void SetUpEverythingFromCommandLine()
        {
            SetUpEverything();
            EditorApplication.Exit(0);
        }

        private static void ConfigureSteamPlugin()
        {
            PluginImporter steamApi = AssetImporter.GetAtPath(STEAM_API_PATH) as PluginImporter;

            if (steamApi == null)
            {
                Debug.LogWarning($"[Shooter] {STEAM_API_PATH} not found; copy steam_api64.dll from BaseDLL_Standalone/lib/Steamworks/Windows-x64");
                return;
            }

            steamApi.SetCompatibleWithAnyPlatform(false);
            steamApi.SetCompatibleWithEditor(true);
            steamApi.SetEditorData(CPU_KEY, X86_64_VALUE);
            steamApi.SetEditorData(OS_KEY, WINDOWS_VALUE);
            steamApi.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, true);
            steamApi.SetPlatformData(BuildTarget.StandaloneWindows64, CPU_KEY, X86_64_VALUE);
            steamApi.SaveAndReimport();
        }
    }
}
