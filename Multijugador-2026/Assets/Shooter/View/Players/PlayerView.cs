using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Authority;
using Shooter.Architecture.Data;
using Shooter.Architecture.Events;
using Shooter.Architecture.Gameplay;
using Shooter.Architecture.Models;
using Shooter.View.Data;
using Shooter.View.Network;
using Shooter.View.Resources;
using UnityEngine;

namespace Shooter.View.Players
{
    public sealed class PlayerView : MonoBehaviour, INetworkView
    {
        private const float TELEPORT_DISTANCE = 5f;
        private const float CAPSULE_CENTER_FACTOR = 0.5f;
        private const float CAMERA_NEAR_CLIP = 0.05f;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkAuthorityRegistry NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthorityRegistry>();
        private PlayerRoster PlayerRoster => ServiceProvider.Instance.GetService<PlayerRoster>();
        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();
        private PrefabsRegistryView PrefabsRegistryView => ServiceProvider.Instance.GetService<PrefabsRegistryView>();

        [SerializeField] private Transform eyes;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private CapsuleCollider hitbox;
        [SerializeField] private LineRenderer tracer;
        [SerializeField] private Color localColor = new Color(0.2f, 0.6f, 1f);
        [SerializeField] private Color remoteColor = new Color(1f, 0.35f, 0.25f);

        private CharacterController characterController;
        private Renderer[] weaponRenderers;
        private PlayerModel model;
        private uint networkID;
        private bool isLocal;
        private bool isSimulatedHere;
        private bool hasPlacedOnce;
        private Camera playerCamera;
        private float tracerSecondsLeft;

        public uint NetworkID => networkID;
        public PlayerModel Model => model;
        public CharacterController CharacterController => characterController;
        public Transform Eyes => eyes;
        public bool IsLocal => isLocal;
        public Camera PlayerCamera => playerCamera;
        public bool HasPlacedOnce => hasPlacedOnce;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            weaponRenderers = eyes.GetComponentsInChildren<Renderer>();
        }

        public void Bind(uint networkID, object model)
        {
            this.networkID = networkID;
            this.model = model as PlayerModel;
            isLocal = PlayerRoster.IsLocalPlayer(networkID);

            PlayerData playerData = GameTables.Player;
            characterController.radius = playerData.capsuleRadius;
            characterController.height = playerData.capsuleHeight;
            characterController.stepOffset = playerData.stepOffset;
            characterController.center = new Vector3(0f, playerData.capsuleHeight * CAPSULE_CENTER_FACTOR, 0f);
            hitbox.radius = playerData.capsuleRadius;
            hitbox.height = playerData.capsuleHeight;
            hitbox.center = characterController.center;
            eyes.localPosition = new Vector3(0f, playerData.eyeHeight, 0f);
            bodyRenderer.sharedMaterial = PrefabsRegistryView.CreateColoredMaterial(isLocal ? localColor : remoteColor);
            tracer.enabled = false;

            if (isLocal)
                CreateCamera();

            ApplySimulation(NetworkAuthority.IsLocalAuthority(networkID));
            EventBus.SubscribeOnlyMainThread<ShotEffectsPlayedEvent>(OnShotEffectsPlayed);
        }

        public void PlaceAt(Vector3 position, float yaw)
        {
            bool wasEnabled = characterController.enabled;
            characterController.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            characterController.enabled = wasEnabled;
            hasPlacedOnce = true;
        }

        public void ApplySimulation(bool isSimulatedHere)
        {
            this.isSimulatedHere = isSimulatedHere;
            characterController.enabled = isSimulatedHere;
            hitbox.enabled = !isSimulatedHere;
        }

        private void LateUpdate()
        {
            if (model == null || !model.IsInitialized)
                return;

            bool shouldSimulate = NetworkAuthority.IsLocalAuthority(networkID);

            if (shouldSimulate != isSimulatedHere)
                ApplySimulation(shouldSimulate);

            if (!isSimulatedHere)
                FollowModel();

            bodyRenderer.enabled = !isLocal && !model.IsDead;

            for (int i = 0; i < weaponRenderers.Length; i++)
            {
                weaponRenderers[i].enabled = !model.IsDead;
            }

            float pitch = TryGetLocalLook(out PlayerInputModel localInput) ? localInput.Pitch : model.Pitch;
            eyes.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            UpdateTracer();
        }

        private void FollowModel()
        {
            Vector3 targetPosition = new Vector3(model.PositionX, model.PositionY, model.PositionZ);

            if (!hasPlacedOnce || Vector3.Distance(transform.position, targetPosition) > TELEPORT_DISTANCE)
            {
                PlaceAt(targetPosition, model.Yaw);
                return;
            }

            float blend = 1f - Mathf.Exp(-GameTables.Player.interpolationSpeed * Time.deltaTime);
            Quaternion rotation = TryGetLocalLook(out PlayerInputModel localInput)
                ? Quaternion.Euler(0f, localInput.Yaw, 0f)
                : Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, model.Yaw, 0f), blend);

            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, targetPosition, blend), rotation);
        }

        private bool TryGetLocalLook(out PlayerInputModel localInput)
        {
            localInput = null;
            return isLocal && PlayerRoster.TryGetLocalInput(out localInput) && localInput.HasLook;
        }

        private void OnShotEffectsPlayed(in ShotEffectsPlayedEvent shotEffectsPlayedEvent)
        {
            if (shotEffectsPlayedEvent.playerNetworkID != networkID || model == null)
                return;

            Vector3 origin = eyes.position;
            Vector3 direction = Quaternion.Euler(model.Pitch, model.Yaw, 0f) * Vector3.forward;
            tracer.SetPosition(0, origin + direction * characterController.radius);
            tracer.SetPosition(1, origin + direction * shotEffectsPlayedEvent.hitDistance);

            if (PrefabsRegistryView.TryGetWeaponView(shotEffectsPlayedEvent.weaponIndex, out WeaponViewData weaponView))
            {
                Color tracerColor = new Color(weaponView.colorRed, weaponView.colorGreen, weaponView.colorBlue);
                tracer.startColor = tracerColor;
                tracer.endColor = tracerColor;
                tracer.widthMultiplier = weaponView.tracerWidth;
                tracerSecondsLeft = weaponView.tracerSeconds;
            }

            tracer.enabled = true;
        }

        private void UpdateTracer()
        {
            if (!tracer.enabled)
                return;

            tracerSecondsLeft -= Time.deltaTime;

            if (tracerSecondsLeft <= 0f)
                tracer.enabled = false;
        }

        private void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Player Camera");
            cameraObject.transform.SetParent(eyes, false);
            playerCamera = cameraObject.AddComponent<Camera>();
            playerCamera.nearClipPlane = CAMERA_NEAR_CLIP;
            cameraObject.AddComponent<AudioListener>();
        }

        public void Unbind()
        {
            if (model == null)
                return;

            EventBus.UnsubscribeOnlyMainThread<ShotEffectsPlayedEvent>(OnShotEffectsPlayed);
            model = null;
        }
    }
}
