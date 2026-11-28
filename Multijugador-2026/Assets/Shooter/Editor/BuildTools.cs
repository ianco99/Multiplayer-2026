using System.IO;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.EditorTools
{
    public static class BuildTools
    {
        private const string CLIENT_PATH_KEY = "Multiplayer2026.ClientBuildPath";
        private const string SERVER_PATH_KEY = "Multiplayer2026.ServerBuildPath";

        private const string CLIENT_PROFILE_ASSET = "Assets/Settings/Build Profiles/Windows Client.asset";
        private const string SERVER_PROFILE_ASSET = "Assets/Settings/Build Profiles/Windows Server.asset";

        private const string CLIENT_EXE_NAME = "Client.exe";
        private const string SERVER_EXE_NAME = "AuthoritativeServer.exe";

        private static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        private static string DefaultClientPath => Path.Combine(ProjectRoot, "Builds", "Client");
        private static string DefaultServerPath => Path.Combine(ProjectRoot, "Builds", "AuthoritativeServer");

        private static string ClientPath
        {
            get => EditorPrefs.GetString(CLIENT_PATH_KEY, DefaultClientPath);
            set => EditorPrefs.SetString(CLIENT_PATH_KEY, value);
        }

        private static string ServerPath
        {
            get => EditorPrefs.GetString(SERVER_PATH_KEY, DefaultServerPath);
            set => EditorPrefs.SetString(SERVER_PATH_KEY, value);
        }

        [MenuItem("Tools/Build/Build Client", false, 0)]
        public static void BuildClient()
        {
            Build("Client", CLIENT_PROFILE_ASSET, ClientPath, CLIENT_EXE_NAME);
        }

        [MenuItem("Tools/Build/Build Server", false, 1)]
        public static void BuildServer()
        {
            Build("Server", SERVER_PROFILE_ASSET, ServerPath, SERVER_EXE_NAME);
        }

        [MenuItem("Tools/Build/Build Client And Server", false, 2)]
        public static void BuildClientAndServer()
        {
            if (Build("Client", CLIENT_PROFILE_ASSET, ClientPath, CLIENT_EXE_NAME))
            {
                Build("Server", SERVER_PROFILE_ASSET, ServerPath, SERVER_EXE_NAME);
            }
        }

        [MenuItem("Tools/Build/Activate Client Profile", false, 20)]
        public static void ActivateClientProfile()
        {
            Activate("Client", CLIENT_PROFILE_ASSET);
        }

        [MenuItem("Tools/Build/Activate Server Profile", false, 21)]
        public static void ActivateServerProfile()
        {
            Activate("Server", SERVER_PROFILE_ASSET);
        }

        [MenuItem("Tools/Build/Set Client Output Path...", false, 40)]
        public static void SetClientOutputPath()
        {
            string selected = EditorUtility.SaveFolderPanel("Client build output folder", ClientPath, "");
            if (!string.IsNullOrEmpty(selected))
            {
                ClientPath = selected;
                Debug.Log($"[Build] Client output path set to {selected}");
            }
        }

        [MenuItem("Tools/Build/Set Server Output Path...", false, 41)]
        public static void SetServerOutputPath()
        {
            string selected = EditorUtility.SaveFolderPanel("Server build output folder", ServerPath, "");
            if (!string.IsNullOrEmpty(selected))
            {
                ServerPath = selected;
                Debug.Log($"[Build] Server output path set to {selected}");
            }
        }

        [MenuItem("Tools/Build/Reset Output Paths", false, 42)]
        public static void ResetOutputPaths()
        {
            EditorPrefs.DeleteKey(CLIENT_PATH_KEY);
            EditorPrefs.DeleteKey(SERVER_PATH_KEY);
            Debug.Log($"[Build] Output paths reset.\nClient: {DefaultClientPath}\nServer: {DefaultServerPath}");
        }

        [MenuItem("Tools/Build/Show Build Settings", false, 43)]
        public static void ShowBuildSettings()
        {
            BuildProfile active = BuildProfile.GetActiveBuildProfile();
            string activeName = active == null ? "<none, using global settings>" : active.name;

            Debug.Log($"[Build] Active profile: {activeName}\n[Build] Client: {Path.Combine(ClientPath, CLIENT_EXE_NAME)}\n[Build] Server: {Path.Combine(ServerPath, SERVER_EXE_NAME)}");
        }

        private static bool Build(string label, string profileAssetPath, string outputDirectory, string exeName)
        {
            BuildProfile profile = LoadProfile(label, profileAssetPath);
            if (profile == null) return false;

            if (BuildProfile.GetActiveBuildProfile() != profile)
            {
                BuildProfile.SetActiveBuildProfile(profile);
                Debug.Log($"[Build] Switched active build profile to {profile.name}");
            }

            Directory.CreateDirectory(outputDirectory);

            BuildPlayerWithProfileOptions options = new BuildPlayerWithProfileOptions
            {
                buildProfile = profile,
                locationPathName = Path.Combine(outputDirectory, exeName),
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Build] {label} succeeded in {summary.totalTime.TotalSeconds:F1}s -> {summary.outputPath} ({summary.totalSize / (1024 * 1024)} MB)");
                return true;
            }

            Debug.LogError($"[Build] {label} {summary.result} with {summary.totalErrors} error(s). Output: {summary.outputPath}");
            return false;
        }

        private static void Activate(string label, string profileAssetPath)
        {
            BuildProfile profile = LoadProfile(label, profileAssetPath);
            if (profile == null) return;

            BuildProfile.SetActiveBuildProfile(profile);
            Debug.Log($"[Build] Active build profile is now {profile.name}");
        }

        private static BuildProfile LoadProfile(string label, string profileAssetPath)
        {
            BuildProfile profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(profileAssetPath);

            if (profile == null)
            {
                Debug.LogError($"[Build] {label} aborted, build profile not found at {profileAssetPath}");
            }

            return profile;
        }
    }
}
