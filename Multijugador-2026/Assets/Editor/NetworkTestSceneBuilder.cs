using System.Collections.Generic;
using Testing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class NetworkTestSceneBuilder
{
    private const string ScenesFolder = "Assets/Scenes";
    private const string ScenePath = ScenesFolder + "/NetworkTestScene.unity";

    [MenuItem("Tools/Build Network Test Scene")]
    public static void BuildScene()
    {
        CreateFolderIfMissing("Assets", "Scenes");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        BuildCamera();
        BuildLight();

        GameObject harnessObject = new GameObject("TestHarness");
        harnessObject.AddComponent<TestHarnessBootstrap>();

        GameObject coordinatorObject = new GameObject("SpawnCoordinator");
        TestSpawnCoordinator spawnCoordinator = coordinatorObject.AddComponent<TestSpawnCoordinator>();

        TestUiWidgets.EnsureEventSystem();
        Canvas canvas = TestUiWidgets.CreateCanvasRoot("TestHudCanvas");

        BuildInfoPanel(canvas.transform, out Text myClientIdLabel, out Text roleLabel, out Text authorityLabel, out Text relayLabel, out Text connectionsLabel);

        BuildConnectionPanel(canvas.transform,
            out InputField addressField, out InputField portField, out InputField usernameField,
            out Button clientAuthModeButton, out Button serverAuthModeButton, out Text selectedModeLabel,
            out Button startServerButton, out Button connectClientButton);

        BuildSpawnPanel(canvas.transform, out Button spawnButton, out Button despawnButton, out Text spawnCountLabel);

        BuildNotesPanel(canvas.transform);

        RectTransform entityListContent = TestUiWidgets.CreateScrollView(canvas.transform, "EntityListScroll", new Vector2(580f, -20f), new Vector2(980f, 770f), out _);

        BuildMetadataPanel(canvas.transform,
            out Button simpleButton, out Button sortableButton, out Button importantButton, out Button importantSortableButton,
            out Button criticalButton, out Button criticalEncryptedButton, out Button burstButton, out Text receivedLogText);

        BuildTrafficPanel(canvas.transform, out Text trafficLogText);

        GameObject hudObject = new GameObject("HudController");
        TestHudController hudController = hudObject.AddComponent<TestHudController>();

        SetSerializedField(hudController, "spawnCoordinator", spawnCoordinator);
        SetSerializedField(hudController, "myClientIdLabel", myClientIdLabel);
        SetSerializedField(hudController, "roleLabel", roleLabel);
        SetSerializedField(hudController, "authorityLabel", authorityLabel);
        SetSerializedField(hudController, "relayLabel", relayLabel);
        SetSerializedField(hudController, "connectionsLabel", connectionsLabel);
        SetSerializedField(hudController, "addressField", addressField);
        SetSerializedField(hudController, "portField", portField);
        SetSerializedField(hudController, "usernameField", usernameField);
        SetSerializedField(hudController, "clientAuthModeButton", clientAuthModeButton);
        SetSerializedField(hudController, "serverAuthModeButton", serverAuthModeButton);
        SetSerializedField(hudController, "selectedModeLabel", selectedModeLabel);
        SetSerializedField(hudController, "startServerButton", startServerButton);
        SetSerializedField(hudController, "connectClientButton", connectClientButton);
        SetSerializedField(hudController, "spawnButton", spawnButton);
        SetSerializedField(hudController, "despawnButton", despawnButton);
        SetSerializedField(hudController, "spawnCountLabel", spawnCountLabel);
        SetSerializedField(hudController, "entityListContent", entityListContent);
        SetSerializedField(hudController, "simpleButton", simpleButton);
        SetSerializedField(hudController, "sortableButton", sortableButton);
        SetSerializedField(hudController, "importantButton", importantButton);
        SetSerializedField(hudController, "importantSortableButton", importantSortableButton);
        SetSerializedField(hudController, "criticalButton", criticalButton);
        SetSerializedField(hudController, "criticalEncryptedButton", criticalEncryptedButton);
        SetSerializedField(hudController, "burstButton", burstButton);
        SetSerializedField(hudController, "receivedLogText", receivedLogText);
        SetSerializedField(hudController, "trafficLogText", trafficLogText);

        RegisterSceneInBuildSettings();

        EditorSceneManager.SaveScene(scene, ScenePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Network test scene generated at " + ScenePath);
    }

    private static void CreateFolderIfMissing(string parent, string name)
    {
        string path = parent + "/" + name;

        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, name);
    }

    private static Camera BuildCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        cameraObject.transform.position = new Vector3(0f, 5f, -10f);
        return camera;
    }

    private static void BuildLight()
    {
        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private static void BuildInfoPanel(Transform canvasTransform, out Text myClientIdLabel, out Text roleLabel, out Text authorityLabel, out Text relayLabel, out Text connectionsLabel)
    {
        RectTransform panel = TestUiWidgets.CreatePanel(canvasTransform, "InfoPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(540f, 160f), new Color(0f, 0f, 0f, 0.55f));

        myClientIdLabel = TestUiWidgets.CreateText(panel, "MyClientIdLabel", "My Client Id: -", new Vector2(10f, -10f), new Vector2(520f, 24f), 16, TextAnchor.UpperLeft);
        roleLabel = TestUiWidgets.CreateText(panel, "RoleLabel", "Role: -", new Vector2(10f, -34f), new Vector2(520f, 24f), 16, TextAnchor.UpperLeft);
        authorityLabel = TestUiWidgets.CreateText(panel, "AuthorityLabel", "Authority Mode: -", new Vector2(10f, -58f), new Vector2(520f, 24f), 16, TextAnchor.UpperLeft);
        relayLabel = TestUiWidgets.CreateText(panel, "RelayLabel", "Relay Mode: -", new Vector2(10f, -82f), new Vector2(520f, 24f), 16, TextAnchor.UpperLeft);
        connectionsLabel = TestUiWidgets.CreateText(panel, "ConnectionsLabel", "Connections: -", new Vector2(10f, -106f), new Vector2(520f, 44f), 14, TextAnchor.UpperLeft);
        connectionsLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
    }

    private static void BuildConnectionPanel(Transform canvasTransform,
        out InputField addressField, out InputField portField, out InputField usernameField,
        out Button clientAuthModeButton, out Button serverAuthModeButton, out Text selectedModeLabel,
        out Button startServerButton, out Button connectClientButton)
    {
        RectTransform panel = TestUiWidgets.CreatePanel(canvasTransform, "ConnectionPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -200f), new Vector2(540f, 180f), new Color(0f, 0f, 0f, 0.55f));

        addressField = TestUiWidgets.CreateInputField(panel, "AddressField", "127.0.0.1", new Vector2(10f, -10f), new Vector2(250f, 30f));
        portField = TestUiWidgets.CreateInputField(panel, "PortField", "5005", new Vector2(270f, -10f), new Vector2(110f, 30f));
        usernameField = TestUiWidgets.CreateInputField(panel, "UsernameField", "Name", new Vector2(390f, -10f), new Vector2(140f, 30f));

        clientAuthModeButton = TestUiWidgets.CreateButton(panel, "ClientAuthModeButton", "Client-Auth", new Vector2(10f, -50f), new Vector2(160f, 30f));
        serverAuthModeButton = TestUiWidgets.CreateButton(panel, "ServerAuthModeButton", "Server-Auth", new Vector2(180f, -50f), new Vector2(160f, 30f));

        selectedModeLabel = TestUiWidgets.CreateText(panel, "SelectedModeLabel", "Selected Mode For Connecting: ClientAuthoritative", new Vector2(10f, -90f), new Vector2(520f, 24f), 14, TextAnchor.UpperLeft);

        startServerButton = TestUiWidgets.CreateButton(panel, "StartServerButton", "Start Server", new Vector2(10f, -130f), new Vector2(250f, 36f));
        connectClientButton = TestUiWidgets.CreateButton(panel, "ConnectClientButton", "Connect As Client", new Vector2(270f, -130f), new Vector2(260f, 36f));
    }

    private static void BuildSpawnPanel(Transform canvasTransform, out Button spawnButton, out Button despawnButton, out Text spawnCountLabel)
    {
        RectTransform panel = TestUiWidgets.CreatePanel(canvasTransform, "SpawnPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -400f), new Vector2(540f, 110f), new Color(0f, 0f, 0f, 0.55f));

        spawnButton = TestUiWidgets.CreateButton(panel, "SpawnButton", "Spawn Entity", new Vector2(10f, -10f), new Vector2(160f, 36f));
        despawnButton = TestUiWidgets.CreateButton(panel, "DespawnButton", "Despawn (NOT IMPLEMENTED)", new Vector2(180f, -10f), new Vector2(350f, 36f));
        spawnCountLabel = TestUiWidgets.CreateText(panel, "SpawnCountLabel", "Spawned Entities: 0", new Vector2(10f, -56f), new Vector2(520f, 24f), 14, TextAnchor.UpperLeft);
    }

    private static void BuildNotesPanel(Transform canvasTransform)
    {
        RectTransform panel = TestUiWidgets.CreatePanel(canvasTransform, "NotesPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -530f), new Vector2(540f, 200f), new Color(0f, 0f, 0f, 0.4f));

        string notes =
            "Known limitations:\n" +
            "- Despawn is not implemented in the DLL (stub handlers).\n" +
            "- Position/rotation only travel with the spawn packet, they do not\n" +
            "  continuously replicate (only ~14 primitive leaf types + enums do).\n" +
            "- A peer that joins after an entity was spawned will not see it\n" +
            "  (spawn-order-based root registration).";

        Text notesText = TestUiWidgets.CreateText(panel, "NotesText", notes, new Vector2(10f, -10f), new Vector2(520f, 180f), 13, TextAnchor.UpperLeft);
        notesText.horizontalOverflow = HorizontalWrapMode.Wrap;
        notesText.verticalOverflow = VerticalWrapMode.Overflow;
        notesText.color = new Color(1f, 0.85f, 0.4f, 1f);
    }

    private static void BuildMetadataPanel(Transform canvasTransform,
        out Button simpleButton, out Button sortableButton, out Button importantButton, out Button importantSortableButton,
        out Button criticalButton, out Button criticalEncryptedButton, out Button burstButton, out Text receivedLogText)
    {
        RectTransform panel = TestUiWidgets.CreatePanel(canvasTransform, "MetadataPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1580f, -20f), new Vector2(320f, 380f), new Color(0f, 0f, 0f, 0.55f));

        simpleButton = TestUiWidgets.CreateButton(panel, "SimpleButton", "Simple", new Vector2(10f, -10f), new Vector2(145f, 30f));
        sortableButton = TestUiWidgets.CreateButton(panel, "SortableButton", "Sortable", new Vector2(165f, -10f), new Vector2(145f, 30f));
        importantButton = TestUiWidgets.CreateButton(panel, "ImportantButton", "Important", new Vector2(10f, -46f), new Vector2(145f, 30f));
        importantSortableButton = TestUiWidgets.CreateButton(panel, "ImportantSortableButton", "ImpSortable", new Vector2(165f, -46f), new Vector2(145f, 30f));
        criticalButton = TestUiWidgets.CreateButton(panel, "CriticalButton", "Critical", new Vector2(10f, -82f), new Vector2(145f, 30f));
        criticalEncryptedButton = TestUiWidgets.CreateButton(panel, "CriticalEncryptedButton", "CriticalEnc", new Vector2(165f, -82f), new Vector2(145f, 30f));
        burstButton = TestUiWidgets.CreateButton(panel, "BurstButton", "Burst x20 (Last Tier Clicked)", new Vector2(10f, -118f), new Vector2(300f, 32f));

        receivedLogText = TestUiWidgets.CreateText(panel, "ReceivedLogText", "", new Vector2(10f, -160f), new Vector2(300f, 210f), 12, TextAnchor.UpperLeft);
        receivedLogText.horizontalOverflow = HorizontalWrapMode.Wrap;
        receivedLogText.verticalOverflow = VerticalWrapMode.Overflow;
    }

    private static void BuildTrafficPanel(Transform canvasTransform, out Text trafficLogText)
    {
        RectTransform panel = TestUiWidgets.CreatePanel(canvasTransform, "TrafficPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1580f, -420f), new Vector2(320f, 300f), new Color(0f, 0f, 0f, 0.55f));

        trafficLogText = TestUiWidgets.CreateText(panel, "TrafficLogText", "", new Vector2(10f, -10f), new Vector2(300f, 280f), 13, TextAnchor.UpperLeft);
        trafficLogText.horizontalOverflow = HorizontalWrapMode.Wrap;
        trafficLogText.verticalOverflow = VerticalWrapMode.Overflow;
    }

    private static void RegisterSceneInBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

        foreach (EditorBuildSettingsScene existing in scenes)
        {
            if (existing.path == ScenePath)
                return;
        }

        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void SetSerializedField(UnityEngine.Object target, string fieldName, UnityEngine.Object value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(fieldName);
        property.objectReferenceValue = value;
        serializedObject.ApplyModifiedProperties();
    }
}
