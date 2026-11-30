using System;
using ianco99.ToolBox.Services;
using Shooter.Architecture.Data;
using Shooter.Architecture.Gameplay;
using Shooter.Architecture.Models;
using Shooter.View.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Shooter.View.Cameras
{
    public sealed class SpectatorCameraView : IDisposable
    {
        private const string MOVE_COMPOSITE = "2DVector";
        private const float FLY_SPEED = 12f;
        private const float START_HEIGHT = 25f;
        private const float START_PITCH = 60f;
        private const float MAX_PITCH = 89f;

        private PlayerRoster PlayerRoster => ServiceProvider.Instance.GetService<PlayerRoster>();
        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();

        private readonly UIFactoryView uiFactory;
        private readonly GameObject cameraObject;
        private readonly Camera spectatorCamera;
        private readonly InputAction moveAction;
        private readonly InputAction lookAction;
        private readonly InputAction lookHoldAction;
        private readonly InputAction ascendAction;
        private readonly InputAction descendAction;
        private float yaw;
        private float pitch;

        public SpectatorCameraView(UIFactoryView uiFactory)
        {
            this.uiFactory = uiFactory;
            cameraObject = new GameObject("Spectator Camera");
            spectatorCamera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            pitch = START_PITCH;
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, START_HEIGHT, 0f), Quaternion.Euler(pitch, yaw, 0f));

            moveAction = new InputAction("Fly", InputActionType.Value);
            moveAction.AddCompositeBinding(MOVE_COMPOSITE)
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            lookAction = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            lookHoldAction = new InputAction("Look Hold", InputActionType.Button, "<Mouse>/rightButton");
            ascendAction = new InputAction("Ascend", InputActionType.Button, "<Keyboard>/e");
            descendAction = new InputAction("Descend", InputActionType.Button, "<Keyboard>/q");

            moveAction.Enable();
            lookAction.Enable();
            lookHoldAction.Enable();
            ascendAction.Enable();
            descendAction.Enable();
        }

        public void Tick(float deltaTime)
        {
            bool hasPlayerCamera = PlayerRoster.TryGetLocalPlayer(out uint playerNetworkID, out PlayerModel player) && player.IsInitialized;
            spectatorCamera.enabled = !hasPlayerCamera;
            cameraObject.GetComponent<AudioListener>().enabled = !hasPlayerCamera;

            if (hasPlayerCamera || uiFactory.IsTyping)
                return;

            if (lookHoldAction.IsPressed())
            {
                Vector2 look = lookAction.ReadValue<Vector2>() * GameTables.Player.lookSensitivity;
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, -MAX_PITCH, MAX_PITCH);
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector2 move = moveAction.ReadValue<Vector2>();
            float vertical = (ascendAction.IsPressed() ? 1f : 0f) - (descendAction.IsPressed() ? 1f : 0f);
            Vector3 velocity = rotation * new Vector3(move.x, 0f, move.y) + Vector3.up * vertical;
            cameraObject.transform.SetPositionAndRotation(cameraObject.transform.position + velocity * FLY_SPEED * deltaTime, rotation);
        }

        public void Dispose()
        {
            moveAction.Dispose();
            lookAction.Dispose();
            lookHoldAction.Dispose();
            ascendAction.Dispose();
            descendAction.Dispose();

            if (cameraObject != null)
                Object.Destroy(cameraObject);
        }
    }
}
