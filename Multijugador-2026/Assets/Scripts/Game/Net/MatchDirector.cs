using System.Collections.Generic;
using Game.Model;
using Game.Simulation;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Messages;
using NetBanana.Packets;
using UnityEngine;

namespace Game.Net
{
    public sealed class MatchDirector : MonoBehaviour
    {
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        public GameModel Model { get; private set; }
        public int LocalFaction { get; private set; } = -1;
        public bool IsMatchReady { get; private set; }
        public string LastRejectReason { get; private set; } = string.Empty;

        public bool IsMyTurn => IsMatchReady && LocalFaction == Model.currentTurnFaction;

        private bool isLockstep;
        private int peerClientId = int.MinValue;
        private float helloResendElapsed;
        private readonly int[] serverFactionClientIds = new int[2];
        private bool factionsBroadcast;

        private void Start()
        {
            Model = new GameModel();
            isLockstep = NetworkService.AuthorityMode == NetworkAuthorityMode.ClientAuthoritative;

            EventBus.Subscribe<ProcessPacketEvent<NetCommandRequest>>(OnCommandReceived);
            EventBus.Subscribe<ProcessPacketEvent<NetCommandRejected>>(OnCommandRejected);
            EventBus.Subscribe<ProcessPacketEvent<NetGameplayTest>>(OnGameplayTestReceived);

            if (!isLockstep)
            {
                EventBus.Raise<StartRootEvent>(typeof(GameModel), Model, -1);
            }
        }

        private void OnDestroy()
        {
            if (!ServiceProvider.Instance.ContainsService<EventBus>())
                return;

            EventBus.UnSubscribe<ProcessPacketEvent<NetCommandRequest>>(OnCommandReceived);
            EventBus.UnSubscribe<ProcessPacketEvent<NetCommandRejected>>(OnCommandRejected);
            EventBus.UnSubscribe<ProcessPacketEvent<NetGameplayTest>>(OnGameplayTestReceived);
        }

        private void Update()
        {
            if (Model == null)
                return;

            if (NetworkService.IsServer)
            {
                TickServerAuthoritative();
                return;
            }

            if (isLockstep)
            {
                TickLockstep();
            }
            else
            {
                TickClientAuthoritative();
            }
        }

        private void TickServerAuthoritative()
        {
            if (Model.matchPhase == MatchPhase.WaitingForPlayers)
            {
                if (NetworkService.Connections.Count < 2)
                    return;

                List<int> clientIds = new List<int>(NetworkService.Connections.Keys);
                clientIds.Sort();
                serverFactionClientIds[0] = clientIds[0];
                serverFactionClientIds[1] = clientIds[1];

                MatchSetup.Run(Model, NetworkService.RandSeed);
                return;
            }

            if (Model.matchPhase == MatchPhase.InProgress && !factionsBroadcast)
            {
                factionsBroadcast = true;
                NetworkService.SendGameplayTest(PacketMetadata.Important,
                    GameProtocolText.BuildFactionAssignment(serverFactionClientIds[0], serverFactionClientIds[1]));
            }
        }

        private void TickClientAuthoritative()
        {
            IsMatchReady = Model.matchPhase == MatchPhase.InProgress && LocalFaction >= 0;
        }

        private void TickLockstep()
        {
            if (peerClientId == int.MinValue)
            {
                ClientManager clientManager = ServiceProvider.Instance.GetService<ClientManager>();

                if (clientManager != null && clientManager.TryGetOtherClientId(out int knownPeerId))
                {
                    peerClientId = knownPeerId;
                    Debug.Log("MatchDirector: found peer clientId=" + peerClientId + " via handshake client list");
                }
            }

            if (peerClientId != int.MinValue)
            {
                if (!IsMatchReady)
                {
                    LocalFaction = NetworkService.MyClientId < peerClientId ? 0 : 1;
                    MatchSetup.Run(Model, NetworkService.RandSeed);
                    IsMatchReady = true;
                    Debug.Log("MatchDirector: lockstep match ready, localFaction=" + LocalFaction);
                }

                return;
            }

            helloResendElapsed += Time.deltaTime;

            if (helloResendElapsed >= 0.5f)
            {
                helloResendElapsed = 0f;
                NetworkService.SendGameplayTest(PacketMetadata.Important, GameProtocolText.LockstepHello);
            }
        }

        public bool SubmitCommand(GameCommand command, out string rejectReason)
        {
            rejectReason = string.Empty;

            if (!IsMatchReady || !IsMyTurn)
            {
                rejectReason = "Not your turn";
                return false;
            }

            if (!CommandController.TryValidate(Model, LocalFaction, command, out rejectReason))
                return false;

            if (isLockstep)
            {
                CommandController.Apply(Model, LocalFaction, command);
            }

            NetworkService.SendCommandRequest((int)command.Type, command.Serialize(), PacketMetadata.Important);
            return true;
        }

        private void OnCommandReceived(in ProcessPacketEvent<NetCommandRequest> callback)
        {
            GameCommand command = GameCommand.Deserialize(callback.message.Args);

            if (NetworkService.IsServer)
            {
                int requesterFaction = ResolveFactionForClient(callback.packet.clientId);

                if (!CommandController.TryValidate(Model, requesterFaction, command, out string reason))
                {
                    NetworkService.RejectCommand(callback.message.CommandId, reason, callback.packet.clientId);
                    return;
                }

                CommandController.Apply(Model, requesterFaction, command);
                return;
            }

            if (isLockstep)
            {
                int remoteFaction = LocalFaction == 0 ? 1 : 0;
                CommandController.Apply(Model, remoteFaction, command);
            }
        }

        private void OnCommandRejected(in ProcessPacketEvent<NetCommandRejected> callback)
        {
            LastRejectReason = callback.message.Reason;
        }

        private void OnGameplayTestReceived(in ProcessPacketEvent<NetGameplayTest> callback)
        {
            string text = callback.message.text;

            if (isLockstep && text == GameProtocolText.LockstepHello)
            {
                if (peerClientId == int.MinValue)
                {
                    peerClientId = callback.packet.clientId;
                    Debug.Log("MatchDirector: found peer clientId=" + peerClientId + " via hello handshake");
                }

                return;
            }

            if (!isLockstep && GameProtocolText.TryParseFactionAssignment(text, out int faction0Id, out int faction1Id))
            {
                LocalFaction = NetworkService.MyClientId == faction0Id ? 0 : 1;
            }
        }

        private int ResolveFactionForClient(int clientId)
        {
            return serverFactionClientIds[0] == clientId ? 0 : 1;
        }
    }
}
