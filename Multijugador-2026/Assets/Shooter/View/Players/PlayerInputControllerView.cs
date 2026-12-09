using System;
using ianco99.ToolBox.Services;
using NetBanana;
using Shooter.Architecture.Data;
using Shooter.Architecture.Gameplay;
using Shooter.Architecture.Models;
using Shooter.View.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shooter.View.Players
{
    public sealed class PlayerInputControllerView : IDisposable
    {
        private const string MOVE_COMPOSITE = "2DVector";
        private const int PISTOL_INDEX = 0;
        private const int RIFLE_INDEX = 1;
        private const float MAX_MOVE_MAGNITUDE = 1f;
        private const float FULL_TURN_DEGREES = 360f;

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private PlayerRoster PlayerRoster => ServiceProvider.Instance.GetService<PlayerRoster>();
        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();

        private readonly UIFactoryView uiFactory;
        private readonly InputAction moveAction;
        private readonly InputAction lookAction;
        private readonly InputAction fireAction;
        private readonly InputAction jumpAction;
        private readonly InputAction reloadAction;
        private readonly InputAction pistolAction;
        private readonly InputAction rifleAction;
        private readonly InputAction toggleCursorAction;
        private float yaw;
        private float pitch;
        private bool hasLook;
        private bool isCursorReleased;
        private bool wasTyping;

        public bool IsCursorReleased => isCursorReleased;

        public PlayerInputControllerView(UIFactoryView uiFactory)
        {
            this.uiFactory = uiFactory;
            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding(MOVE_COMPOSITE)
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            moveAction.AddBinding("<Gamepad>/leftStick");

            lookAction = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            fireAction = new InputAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
            fireAction.AddBinding("<Gamepad>/rightTrigger");
            jumpAction = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            jumpAction.AddBinding("<Gamepad>/buttonSouth");
            reloadAction = new InputAction("Reload", InputActionType.Button, "<Keyboard>/r");
            reloadAction.AddBinding("<Gamepad>/buttonWest");
            pistolAction = new InputAction("Pistol", InputActionType.Button, "<Keyboard>/1");
            rifleAction = new InputAction("Rifle", InputActionType.Button, "<Keyboard>/2");
            toggleCursorAction = new InputAction("Toggle Cursor", InputActionType.Button, "<Keyboard>/escape");

            moveAction.Enable();
            lookAction.Enable();
            fireAction.Enable();
            jumpAction.Enable();
            reloadAction.Enable();
            pistolAction.Enable();
            rifleAction.Enable();
            toggleCursorAction.Enable();
        }

        public void Tick(float deltaTime)
        {
            if (!PlayerRoster.TryGetLocalInput(out PlayerInputModel input) ||
                !PlayerRoster.TryGetLocalPlayer(out uint playerNetworkID, out PlayerModel player) || !player.IsInitialized)
                return;

            if (!hasLook)
            {
                yaw = player.Yaw;
                pitch = player.Pitch;
                hasLook = true;
            }

            if (toggleCursorAction.WasPressedThisFrame() && !wasTyping)
                isCursorReleased = !isCursorReleased;

            wasTyping = uiFactory.IsTyping;
            bool isMatchOver = NetworkService.Session.HasEnded || !NetworkService.IsRunning;
            bool isCursorFree = isCursorReleased || isMatchOver || uiFactory.IsTyping;
            Cursor.lockState = isCursorFree ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = isCursorFree;

            if (isCursorFree)
            {
                input.SetMove(0f, 0f);
                input.SetFireHeld(false);
                return;
            }

            PlayerData playerData = GameTables.Player;
            Vector2 move = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), MAX_MOVE_MAGNITUDE);
            Vector2 look = lookAction.ReadValue<Vector2>() * playerData.lookSensitivity;
            yaw = Mathf.Repeat(yaw + look.x, FULL_TURN_DEGREES);
            pitch = Mathf.Clamp(pitch - look.y, -playerData.maxPitch, playerData.maxPitch);

            input.SetMove(move.x, move.y);
            input.SetLook(yaw, pitch);
            input.SetFireHeld(fireAction.IsPressed());

            if (fireAction.WasPressedThisFrame())
                input.RequestFire();

            if (jumpAction.WasPressedThisFrame())
                input.RequestJump();

            if (reloadAction.WasPressedThisFrame())
                input.RequestReload();

            if (pistolAction.WasPressedThisFrame())
                input.RequestWeapon(PISTOL_INDEX);

            if (rifleAction.WasPressedThisFrame())
                input.RequestWeapon(RIFLE_INDEX);
        }

        public void Dispose()
        {
            moveAction.Dispose();
            lookAction.Dispose();
            fireAction.Dispose();
            jumpAction.Dispose();
            reloadAction.Dispose();
            pistolAction.Dispose();
            rifleAction.Dispose();
            toggleCursorAction.Dispose();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
