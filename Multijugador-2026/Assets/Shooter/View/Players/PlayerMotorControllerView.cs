using System;
using System.Collections.Generic;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Authority;
using Shooter.Architecture.Data;
using Shooter.Architecture.Gameplay;
using Shooter.Architecture.Models;
using Shooter.View.Network;
using UnityEngine;

namespace Shooter.View.Players
{
    public sealed class PlayerMotorControllerView : IDisposable
    {
        private const float GROUNDED_STICK_SPEED = -1f;
        private const float MAX_MOVE_MAGNITUDE = 1f;

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkAuthorityRegistry NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthorityRegistry>();
        private PlayerRoster PlayerRoster => ServiceProvider.Instance.GetService<PlayerRoster>();
        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();

        private readonly NetworkViewFactory networkViewFactory;
        private readonly Dictionary<uint, MotorState> motorStateByPlayer;

        public PlayerMotorControllerView(NetworkViewFactory networkViewFactory)
        {
            this.networkViewFactory = networkViewFactory;
            motorStateByPlayer = new Dictionary<uint, MotorState>();
        }

        public void Tick(float deltaTime)
        {
            bool isPlaying = NetworkService.Session.IsPlaying;
            IReadOnlyList<uint> playerNetworkIDs = PlayerRoster.PlayerNetworkIDs;

            for (int i = 0; i < playerNetworkIDs.Count; i++)
            {
                uint playerNetworkID = playerNetworkIDs[i];

                if (!NetworkAuthority.IsLocalAuthority(playerNetworkID) || !PlayerRoster.TryGetPlayer(playerNetworkID, out PlayerModel player) || !player.IsInitialized)
                    continue;

                if (!networkViewFactory.TryGetInstance(playerNetworkID, out GameObject instance) || !PlayerRoster.TryGetOwnerOf(playerNetworkID, out int ownerClientID))
                    continue;

                PlayerView playerView = instance.GetComponent<PlayerView>();
                playerView.ApplySimulation(true);

                if (!playerView.HasPlacedOnce)
                    playerView.PlaceAt(new Vector3(player.PositionX, player.PositionY, player.PositionZ), player.Yaw);

                PlayerRoster.TryGetInputOf(ownerClientID, out PlayerInputModel input);
                Move(playerNetworkID, player, input, playerView, isPlaying && !player.IsDead, deltaTime);
            }
        }

        private void Move(uint playerNetworkID, PlayerModel player, PlayerInputModel input, PlayerView playerView, bool canAct, float deltaTime)
        {
            PlayerData playerData = GameTables.Player;
            CharacterController characterController = playerView.CharacterController;

            if (!motorStateByPlayer.TryGetValue(playerNetworkID, out MotorState motorState))
                motorState = new MotorState(input == null ? 0 : input.JumpSequence);

            bool hasLook = input != null && input.HasLook;
            float yaw = hasLook ? input.Yaw : player.Yaw;
            float pitch = hasLook ? input.Pitch : player.Pitch;
            Vector3 horizontalVelocity = Vector3.zero;

            if (canAct && input != null)
            {
                Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
                Vector3 direction = Vector3.ClampMagnitude(heading * new Vector3(input.MoveX, 0f, input.MoveZ), MAX_MOVE_MAGNITUDE);
                horizontalVelocity = direction * playerData.moveSpeed * player.SpeedMultiplier;
            }

            bool isGrounded = characterController.isGrounded;

            if (isGrounded && motorState.verticalSpeed < 0f)
                motorState.verticalSpeed = GROUNDED_STICK_SPEED;

            if (input != null)
            {
                bool isJumpRequested = input.JumpSequence > motorState.lastJumpSequence;
                motorState.lastJumpSequence = input.JumpSequence;

                if (isJumpRequested && canAct && isGrounded)
                    motorState.verticalSpeed = playerData.jumpSpeed * player.JumpMultiplier;
            }

            motorState.verticalSpeed += playerData.gravity * deltaTime;
            Vector3 velocity = horizontalVelocity + Vector3.up * motorState.verticalSpeed;
            characterController.Move(velocity * deltaTime);
            playerView.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            motorStateByPlayer[playerNetworkID] = motorState;

            Vector3 position = playerView.transform.position;
            player.SetMotion(position.x, position.y, position.z, yaw, pitch, characterController.isGrounded);
        }

        public void Dispose()
        {
            motorStateByPlayer.Clear();
        }

        private struct MotorState
        {
            public float verticalSpeed;
            public int lastJumpSequence;

            public MotorState(int lastJumpSequence)
            {
                verticalSpeed = 0f;
                this.lastJumpSequence = lastJumpSequence;
            }
        }
    }
}
