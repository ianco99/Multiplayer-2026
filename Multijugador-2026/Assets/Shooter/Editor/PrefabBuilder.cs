using Shooter.View.Players;
using Shooter.View.PowerUps;
using Shooter.View.UI;
using UnityEditor;
using UnityEngine;

namespace Shooter.Editor
{
    public static class PrefabBuilder
    {
        private const string RESOURCES_FOLDER = "Assets/Resources";
        private const string PREFABS_FOLDER = "Assets/Resources/Prefabs";
        private const string MATERIALS_FOLDER = "Assets/Resources/Materials";
        private const string BASE_MATERIAL_PATH = "Assets/Resources/Materials/Base.mat";
        private const string TRACER_MATERIAL_PATH = "Assets/Resources/Materials/Tracer.mat";
        private const string BLASTER_MATERIAL_PATH = "Assets/Resources/Materials/Blaster.mat";
        private const string BANANA_MATERIAL_PATH = "Assets/Resources/Materials/Banana.mat";
        private const string BANANA_MODEL_PATH = "Assets/Models/item-banana.fbx";
        private const string BLASTER_MODEL_PATH = "Assets/Models/blaster-a.fbx";
        private const string LIT_SHADER_NAME = "Universal Render Pipeline/Lit";
        private const string UNLIT_SHADER_NAME = "Universal Render Pipeline/Unlit";
        private const float DEFAULT_CAPSULE_HEIGHT = 2f;
        private const float DEFAULT_CAPSULE_RADIUS = 0.5f;
        private const float DEFAULT_EYE_HEIGHT = 1.6f;
        private const float BANANA_SCALE = 2f;
        private const float BLASTER_SCALE = 0.6f;
        private const float TRACER_WIDTH = 0.05f;
        private const float CAPSULE_CENTER_FACTOR = 0.5f;
        private const int TRACER_POINT_COUNT = 2;

        private static readonly Vector3 weaponOffset = new Vector3(0.25f, -0.2f, 0.55f);
        private static readonly Color blasterColor = new Color(0.25f, 0.28f, 0.34f);
        private static readonly Color bananaColor = new Color(1f, 0.85f, 0.2f);

        [MenuItem("Shooter/Build Prefabs", false, 10)]
        public static void BuildPrefabs()
        {
            EnsureFolder("Assets", "Resources");
            EnsureFolder(RESOURCES_FOLDER, "Prefabs");
            EnsureFolder(RESOURCES_FOLDER, "Materials");

            Material baseMaterial = CreateMaterial(BASE_MATERIAL_PATH, LIT_SHADER_NAME, Color.white);
            Material tracerMaterial = CreateMaterial(TRACER_MATERIAL_PATH, UNLIT_SHADER_NAME, Color.yellow);
            Material blasterMaterial = CreateMaterial(BLASTER_MATERIAL_PATH, LIT_SHADER_NAME, blasterColor);
            Material bananaMaterial = CreateMaterial(BANANA_MATERIAL_PATH, LIT_SHADER_NAME, bananaColor);

            BuildPlayerPrefab(baseMaterial, tracerMaterial, blasterMaterial);
            BuildPowerUpPrefab(bananaMaterial);
            BuildComponentPrefab<SessionView>("SessionView");
            BuildComponentPrefab<ChatView>("ChatView");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Shooter] Prefabs written to {PREFABS_FOLDER}");
        }

        private static void BuildPlayerPrefab(Material baseMaterial, Material tracerMaterial, Material blasterMaterial)
        {
            GameObject root = new GameObject("Player");
            CharacterController characterController = root.AddComponent<CharacterController>();
            characterController.height = DEFAULT_CAPSULE_HEIGHT;
            characterController.radius = DEFAULT_CAPSULE_RADIUS;
            characterController.center = new Vector3(0f, DEFAULT_CAPSULE_HEIGHT * CAPSULE_CENTER_FACTOR, 0f);

            CapsuleCollider hitbox = root.AddComponent<CapsuleCollider>();
            hitbox.height = DEFAULT_CAPSULE_HEIGHT;
            hitbox.radius = DEFAULT_CAPSULE_RADIUS;
            hitbox.center = characterController.center;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = characterController.center;
            MeshRenderer bodyRenderer = body.GetComponent<MeshRenderer>();
            bodyRenderer.sharedMaterial = baseMaterial;

            GameObject eyes = new GameObject("Eyes");
            eyes.transform.SetParent(root.transform, false);
            eyes.transform.localPosition = new Vector3(0f, DEFAULT_EYE_HEIGHT, 0f);
            AttachModel(BLASTER_MODEL_PATH, eyes.transform, weaponOffset, BLASTER_SCALE);
            ApplyMaterial(eyes.transform, blasterMaterial);

            GameObject tracerObject = new GameObject("Tracer");
            tracerObject.transform.SetParent(root.transform, false);
            LineRenderer tracer = tracerObject.AddComponent<LineRenderer>();
            tracer.positionCount = TRACER_POINT_COUNT;
            tracer.useWorldSpace = true;
            tracer.widthMultiplier = TRACER_WIDTH;
            tracer.sharedMaterial = tracerMaterial;
            tracer.enabled = false;

            PlayerView playerView = root.AddComponent<PlayerView>();
            SerializedObject serializedView = new SerializedObject(playerView);
            serializedView.FindProperty("eyes").objectReferenceValue = eyes.transform;
            serializedView.FindProperty("bodyRenderer").objectReferenceValue = bodyRenderer;
            serializedView.FindProperty("hitbox").objectReferenceValue = hitbox;
            serializedView.FindProperty("tracer").objectReferenceValue = tracer;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, "Player");
        }

        private static void BuildPowerUpPrefab(Material bananaMaterial)
        {
            GameObject root = new GameObject("PowerUp");
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            if (!AttachModel(BANANA_MODEL_PATH, visual.transform, Vector3.zero, BANANA_SCALE))
            {
                GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(sphere.GetComponent<Collider>());
                sphere.transform.SetParent(visual.transform, false);
            }

            ApplyMaterial(visual.transform, bananaMaterial);

            PowerUpView powerUpView = root.AddComponent<PowerUpView>();
            SerializedObject serializedView = new SerializedObject(powerUpView);
            serializedView.FindProperty("visual").objectReferenceValue = visual.transform;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, "PowerUp");
        }

        private static void BuildComponentPrefab<ComponentType>(string prefabName) where ComponentType : Component
        {
            GameObject root = new GameObject(prefabName);
            root.AddComponent<ComponentType>();
            SavePrefab(root, prefabName);
        }

        private static bool AttachModel(string modelPath, Transform parent, Vector3 localPosition, float scale)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);

            if (model == null)
            {
                Debug.LogWarning($"[Shooter] Model not found at {modelPath}");
                return false;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = localPosition;
            instance.transform.localScale = Vector3.one * scale;

            Collider[] colliders = instance.GetComponentsInChildren<Collider>();

            for (int i = 0; i < colliders.Length; i++)
            {
                Object.DestroyImmediate(colliders[i]);
            }

            return true;
        }

        private static void ApplyMaterial(Transform parent, Material material)
        {
            Renderer[] renderers = parent.GetComponentsInChildren<Renderer>();

            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterial = material;
            }
        }

        private static Material CreateMaterial(string materialPath, string shaderName, Color color)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);

            if (material != null)
                return material;

            Shader shader = Shader.Find(shaderName);

            if (shader == null)
                throw new MissingReferenceException($"Shader {shaderName} not found; is the Universal Render Pipeline package installed?");

            material = new Material(shader);
            material.color = color;
            AssetDatabase.CreateAsset(material, materialPath);
            return material;
        }

        private static void SavePrefab(GameObject root, string prefabName)
        {
            PrefabUtility.SaveAsPrefabAsset(root, $"{PREFABS_FOLDER}/{prefabName}.prefab");
            Object.DestroyImmediate(root);
        }

        private static void EnsureFolder(string parentFolder, string folderName)
        {
            if (!AssetDatabase.IsValidFolder($"{parentFolder}/{folderName}"))
                AssetDatabase.CreateFolder(parentFolder, folderName);
        }
    }
}
