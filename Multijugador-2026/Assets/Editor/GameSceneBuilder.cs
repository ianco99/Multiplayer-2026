using System;
using System.Collections.Generic;
using Game.Net;
using Game.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class GameSceneBuilder
{
    private const string ScenesFolder = "Assets/Scenes";
    private const string PrefabsFolder = "Assets/Prefabs/Game";
    private const string MaterialsFolder = "Assets/Materials/Game";

    [MenuItem("Tools/4X Game/Build Game Scene And Prefabs")]
    public static void BuildAll()
    {
        EnsureFolders();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material faction0Material = CreateOrLoadMaterial("Faction0Material", new Color(0.2f, 0.4f, 0.9f));
        Material faction1Material = CreateOrLoadMaterial("Faction1Material", new Color(0.9f, 0.3f, 0.2f));

        UnitView unitPrefab = BuildUnitPrefab();
        CastleView castlePrefab = BuildCastlePrefab();

        if (unitPrefab == null)
            Debug.LogError("GameSceneBuilder: unitPrefab came back null after BuildUnitPrefab.");

        if (castlePrefab == null)
            Debug.LogError("GameSceneBuilder: castlePrefab came back null after BuildCastlePrefab.");

        BuildGameScene(unitPrefab, castlePrefab, faction0Material, faction1Material);
        BuildAuthoritativeServerScene();

        RegisterScenesInBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("4X game scene and prefabs generated.");
    }

    private static void EnsureFolders()
    {
        CreateFolderIfMissing("Assets", "Scenes");
        CreateFolderIfMissing("Assets", "Prefabs");
        CreateFolderIfMissing("Assets/Prefabs", "Game");
        CreateFolderIfMissing("Assets", "Materials");
        CreateFolderIfMissing("Assets/Materials", "Game");
    }

    private static void CreateFolderIfMissing(string parent, string name)
    {
        string path = parent + "/" + name;

        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, name);
    }

    private static Material CreateOrLoadMaterial(string name, Color color)
    {
        string path = MaterialsFolder + "/" + name + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (existing != null)
            return existing;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
            shader = Shader.Find("Standard");

        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        Material material = new Material(shader);
        material.color = color;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static UnitView BuildUnitPrefab()
    {
        string path = PrefabsFolder + "/UnitView.prefab";

        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        root.name = "UnitView";
        root.transform.localScale = new Vector3(0.6f, 0.5f, 0.6f);
        UnityEngine.Object.DestroyImmediate(root.GetComponent<Collider>());

        TextMesh hpLabel = BuildHpLabel(root.transform, 0.9f);

        UnitView unitView = root.AddComponent<UnitView>();
        SetSerializedField(unitView, "bodyRenderer", root.GetComponent<Renderer>());
        SetSerializedField(unitView, "hpLabel", hpLabel);

        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        GameObject loadedAsset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        return loadedAsset.GetComponent<UnitView>();
    }

    private static CastleView BuildCastlePrefab()
    {
        string path = PrefabsFolder + "/CastleView.prefab";

        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Cube);
        root.name = "CastleView";
        root.transform.localScale = new Vector3(1.6f, 1.6f, 1.6f);
        UnityEngine.Object.DestroyImmediate(root.GetComponent<Collider>());

        TextMesh hpLabel = BuildHpLabel(root.transform, 1.6f);

        CastleView castleView = root.AddComponent<CastleView>();
        SetSerializedField(castleView, "bodyRenderer", root.GetComponent<Renderer>());
        SetSerializedField(castleView, "hpLabel", hpLabel);

        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        GameObject loadedAsset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        return loadedAsset.GetComponent<CastleView>();
    }

    private static TextMesh BuildHpLabel(Transform parent, float heightOffset)
    {
        GameObject labelObject = new GameObject("HpLabel");
        labelObject.transform.SetParent(parent);
        labelObject.transform.localPosition = new Vector3(0f, heightOffset, 0f);

        TextMesh textMesh = labelObject.AddComponent<TextMesh>();
        textMesh.characterSize = 0.15f;
        textMesh.fontSize = 48;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.color = Color.white;
        textMesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        MeshRenderer meshRenderer = labelObject.GetComponent<MeshRenderer>();

        if (meshRenderer != null && textMesh.font != null)
            meshRenderer.sharedMaterial = textMesh.font.material;

        return textMesh;
    }

    private static void BuildGameScene(UnitView unitPrefab, CastleView castlePrefab, Material faction0Material, Material faction1Material)
    {
        Scene scene = SceneManager.GetActiveScene();

        BuildBoard();
        Camera camera = BuildCamera();
        BuildLight();

        GameObject logicRoot = new GameObject("GameLogic");
        MatchDirector matchDirector = logicRoot.AddComponent<MatchDirector>();
        logicRoot.AddComponent<ServerChatRelay>();

        GameObject viewRoot = new GameObject("GameView");
        GameView gameView = viewRoot.AddComponent<GameView>();
        SetSerializedField(gameView, "matchDirector", matchDirector);
        SetSerializedField(gameView, "unitPrefab", unitPrefab);
        SetSerializedField(gameView, "castlePrefab", castlePrefab);
        SetSerializedField(gameView, "faction0Material", faction0Material);
        SetSerializedField(gameView, "faction1Material", faction1Material);

        GameObject inputRoot = new GameObject("BoardInput");
        BoardInputController inputController = inputRoot.AddComponent<BoardInputController>();
        SetSerializedField(inputController, "matchDirector", matchDirector);
        SetSerializedField(inputController, "boardCamera", camera);
        SetSerializedInt(inputController, "boardLayerMask", ~0);

        BuildHudCanvas(matchDirector, inputController);
        BuildChatCanvas();

        string scenePath = ScenesFolder + "/GameScene.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
    }

    private static void BuildAuthoritativeServerScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject bootObject = new GameObject("ServerBootstrap");
        Type networkStartupType = Type.GetType("Gameplay.NetworkStartup, Assembly-CSharp");

        if (networkStartupType != null)
        {
            Component networkStartup = bootObject.AddComponent(networkStartupType);
            SetSerializedBool(networkStartup, "IsGameServer", true);
        }
        else
        {
            Debug.LogWarning("Gameplay.NetworkStartup type not found; add it to ServerBootstrap manually with IsGameServer enabled.");
        }

        bootObject.AddComponent<AuthoritativeServerBootstrap>();

        string scenePath = ScenesFolder + "/AuthoritativeServerScene.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
    }

    private static void BuildBoard()
    {
        GameObject board = GameObject.CreatePrimitive(PrimitiveType.Plane);
        board.name = "Board";
        board.transform.position = new Vector3(14.5f, -0.05f, 14.5f);
        board.transform.localScale = new Vector3(3f, 1f, 3f);
    }

    private static Camera BuildCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        cameraObject.transform.position = new Vector3(14.5f, 28f, -6f);
        cameraObject.transform.rotation = Quaternion.Euler(60f, 0f, 0f);
        return camera;
    }

    private static void BuildLight()
    {
        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null)
            return;

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<StandaloneInputModule>();
    }

    private static Canvas BuildCanvasRoot(string name)
    {
        GameObject canvasObject = new GameObject(name, typeof(RectTransform));
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<CanvasScaler>();
        canvasObject.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private static Text CreateText(Transform parent, string name, string content, Vector2 anchoredPosition, Vector2 sizeDelta, int fontSize)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);

        RectTransform rectTransform = textObject.GetComponent<RectTransform>();
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;

        Text text = textObject.AddComponent<Text>();
        text.text = content;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;

        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rectTransform = buttonObject.GetComponent<RectTransform>();
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;

        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.15f, 0.15f, 0.15f, 0.85f);

        Button button = buttonObject.AddComponent<Button>();

        CreateText(buttonObject.transform, "Label", label, Vector2.zero, sizeDelta, 20);

        return button;
    }

    private static InputField CreateInputField(Transform parent, string name, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        GameObject inputObject = new GameObject(name, typeof(RectTransform));
        inputObject.transform.SetParent(parent, false);

        RectTransform rectTransform = inputObject.GetComponent<RectTransform>();
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;

        Image image = inputObject.AddComponent<Image>();
        image.color = Color.white;

        InputField inputField = inputObject.AddComponent<InputField>();

        Text placeholderText = CreateText(inputObject.transform, "Placeholder", "Type a message...", Vector2.zero, sizeDelta, 16);
        placeholderText.color = new Color(0.5f, 0.5f, 0.5f, 1f);
        placeholderText.fontStyle = FontStyle.Italic;
        inputField.placeholder = placeholderText;

        Text valueText = CreateText(inputObject.transform, "Text", "", Vector2.zero, sizeDelta, 16);
        valueText.color = Color.black;
        inputField.textComponent = valueText;

        return inputField;
    }

    private static void BuildHudCanvas(MatchDirector matchDirector, BoardInputController inputController)
    {
        EnsureEventSystem();
        Canvas canvas = BuildCanvasRoot("HudCanvas");

        Text statusLabel = CreateText(canvas.transform, "StatusLabel", "Waiting...", new Vector2(0f, 300f), new Vector2(600f, 40f), 28);
        Text rejectLabel = CreateText(canvas.transform, "RejectLabel", "", new Vector2(0f, 260f), new Vector2(600f, 30f), 20);
        rejectLabel.color = Color.yellow;

        Button endTurnButton = CreateButton(canvas.transform, "EndTurnButton", "End Turn", new Vector2(500f, -300f), new Vector2(160f, 50f));
        Button moveModeButton = CreateButton(canvas.transform, "MoveModeButton", "Move", new Vector2(-500f, -300f), new Vector2(140f, 50f));
        Button createModeButton = CreateButton(canvas.transform, "CreateModeButton", "Create", new Vector2(-340f, -300f), new Vector2(140f, 50f));

        GameObject winnerBanner = new GameObject("WinnerBanner", typeof(RectTransform));
        winnerBanner.transform.SetParent(canvas.transform, false);
        RectTransform bannerRect = winnerBanner.GetComponent<RectTransform>();
        bannerRect.anchoredPosition = Vector2.zero;
        bannerRect.sizeDelta = new Vector2(500f, 150f);
        Image bannerImage = winnerBanner.AddComponent<Image>();
        bannerImage.color = new Color(0f, 0f, 0f, 0.85f);
        Text winnerLabel = CreateText(winnerBanner.transform, "WinnerLabel", "Victory!", Vector2.zero, new Vector2(480f, 100f), 48);

        GameObject hudObject = new GameObject("TurnHudView");
        TurnHudView hudView = hudObject.AddComponent<TurnHudView>();
        SetSerializedField(hudView, "matchDirector", matchDirector);
        SetSerializedField(hudView, "inputController", inputController);
        SetSerializedField(hudView, "statusLabel", statusLabel);
        SetSerializedField(hudView, "rejectLabel", rejectLabel);
        SetSerializedField(hudView, "endTurnButton", endTurnButton);
        SetSerializedField(hudView, "moveModeButton", moveModeButton);
        SetSerializedField(hudView, "createModeButton", createModeButton);
        SetSerializedField(hudView, "winnerBanner", winnerBanner);
        SetSerializedField(hudView, "winnerLabel", winnerLabel);
    }

    private static void BuildChatCanvas()
    {
        EnsureEventSystem();
        Canvas canvas = BuildCanvasRoot("ChatCanvas");

        GameObject panel = new GameObject("ChatPanel", typeof(RectTransform));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 0f);
        panelRect.anchorMax = new Vector2(0f, 0f);
        panelRect.pivot = new Vector2(0f, 0f);
        panelRect.anchoredPosition = new Vector2(20f, 20f);
        panelRect.sizeDelta = new Vector2(420f, 260f);
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.5f);

        Text messagesText = CreateText(panel.transform, "Messages", "", new Vector2(0f, 40f), new Vector2(400f, 180f), 16);
        messagesText.alignment = TextAnchor.LowerLeft;
        messagesText.horizontalOverflow = HorizontalWrapMode.Wrap;
        messagesText.verticalOverflow = VerticalWrapMode.Overflow;

        InputField inputField = CreateInputField(panel.transform, "InputMessage", new Vector2(0f, -100f), new Vector2(400f, 40f));

        ChatScreen chatScreen = panel.AddComponent<ChatScreen>();
        chatScreen.messages = messagesText;
        chatScreen.inputMessage = inputField;
    }

    private static void RegisterScenesInBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

        AddSceneIfMissing(scenes, ScenesFolder + "/GameScene.unity");
        AddSceneIfMissing(scenes, ScenesFolder + "/AuthoritativeServerScene.unity");

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void AddSceneIfMissing(List<EditorBuildSettingsScene> scenes, string path)
    {
        foreach (EditorBuildSettingsScene scene in scenes)
        {
            if (scene.path == path)
                return;
        }

        scenes.Add(new EditorBuildSettingsScene(path, true));
    }

    private static void SetSerializedField(UnityEngine.Object target, string fieldName, UnityEngine.Object value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(fieldName);
        property.objectReferenceValue = value;
        serializedObject.ApplyModifiedProperties();
    }

    private static void SetSerializedInt(UnityEngine.Object target, string fieldName, int value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(fieldName);
        property.intValue = value;
        serializedObject.ApplyModifiedProperties();
    }

    private static void SetSerializedBool(UnityEngine.Object target, string fieldName, bool value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(fieldName);
        property.boolValue = value;
        serializedObject.ApplyModifiedProperties();
    }
}
