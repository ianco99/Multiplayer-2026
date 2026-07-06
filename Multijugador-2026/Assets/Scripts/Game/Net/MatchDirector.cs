using Game.Model;
using Game.Simulation;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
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

        private void Start()
        {
            Model = new GameModel();
            isLockstep = NetworkService.AuthorityMode == NetworkAuthorityMode.ClientAuthoritative;

            EventBus.Subscribe<ProcessPacketEvent<NetCommandRequest>>(OnCommandReceived);
            EventBus.Subscribe<ProcessPacketEvent<NetCommandRejected>>(OnCommandRejected);
            EventBus.Subscribe<ProcessPacketEvent<NetHandshakeAcknowledge>>(OnGameServerHandshakeAck);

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
            EventBus.UnSubscribe<ProcessPacketEvent<NetHandshakeAcknowledge>>(OnGameServerHandshakeAck);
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

            if (!isLockstep)
            {
                IsMatchReady = Model.matchPhase == MatchPhase.InProgress && LocalFaction >= 0;
            }
        }

        private void TickServerAuthoritative()
        {
            if (Model.matchPhase != MatchPhase.WaitingForPlayers)
                return;

            if (NetworkService.Connections.Count < 2)
                return;

            MatchSetup.Run(Model, NetworkService.RandSeed);
        }

        private void OnGameServerHandshakeAck(in ProcessPacketEvent<NetHandshakeAcknowledge> callback)
        {
            if (LocalFaction >= 0)
                return;

            LocalFaction = NetworkService.MyClientId;
            Debug.Log("MatchDirector: localFaction=" + LocalFaction + " (own clientId)");

            if (isLockstep)
            {
                MatchSetup.Run(Model, NetworkService.RandSeed);
                IsMatchReady = true;
                Debug.Log("MatchDirector: lockstep match ready");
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
                int requesterFaction = callback.packet.clientId;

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
    }
}
