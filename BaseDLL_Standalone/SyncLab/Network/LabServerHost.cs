using System;
using System.Collections.Generic;
using System.IO;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Authority;
using NetBanana.Chat;
using NetBanana.Connections;
using NetBanana.Connections.Events;
using NetBanana.Factory;
using NetBanana.Handshake;
using NetBanana.Relay;
using NetBanana.Session;
using NetBanana.Transport;
using SyncLab.Models;

namespace SyncLab.Network
{
    public sealed class LabServerHost
    {
        private const string BANNED_TERM = "badword";
        private const float CUBE_SPEED = 1f;
        private const float MATCH_END_GRACE_SECONDS = 2f;
        private const string BAN_FILE_NAME_PREFIX = "synclab_banned_users_";
        private const string BAN_FILE_EXTENSION = ".txt";

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
        private HandshakeProtocol HandshakeProtocol => ServiceProvider.Instance.GetService<HandshakeProtocol>();
        private RelayForwarder RelayForwarder => ServiceProvider.Instance.GetService<RelayForwarder>();
        private ChatModerator ChatModerator => ServiceProvider.Instance.GetService<ChatModerator>();
        private BanRegistry BanRegistry => ServiceProvider.Instance.GetService<BanRegistry>();
        private SessionController SessionController => ServiceProvider.Instance.GetService<SessionController>();
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkAuthorityRegistry NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthorityRegistry>();

        private readonly SyncLabArguments arguments;
        private readonly List<LabCubeModel> cubes;

        public LabServerHost(SyncLabArguments arguments)
        {
            this.arguments = arguments;
            cubes = new List<LabCubeModel>();
        }

        public void Run()
        {
            using (SyncLabNode node = new SyncLabNode("[server]"))
            {
                NetworkAuthorityMode authority = arguments.Authority == "client" ? NetworkAuthorityMode.ClientAuthoritative : NetworkAuthorityMode.ServerAuthoritative;
                TransportKind transport = arguments.Transport == "tcp" ? TransportKind.Tcp : TransportKind.Udp;

                if (arguments.ReconnectWindowSeconds > 0f)
                    HandshakeProtocol.SetPolicy(new SessionHandshakePolicy(authority));
                else
                    HandshakeProtocol.SetPolicy(new AcceptPlayersHandshakePolicy());

                RelayForwarder.SetEnabled(authority == NetworkAuthorityMode.ClientAuthoritative);
                ChatModerator.BannedTermsFilter.SetTerms(new string[] { BANNED_TERM });
                BanRegistry.SetFilePath(StartEmptyBanFile());
                SessionController.Configure(arguments.Players, new List<string>(), arguments.ReconnectWindowSeconds, MATCH_END_GRACE_SECONDS, "Lab");
                EventBus.Subscribe<PeerAdmittedEvent>(OnPeerAdmitted);

                NetworkService.StartServer(NetworkStartSettings.ForServer(transport, arguments.Port, authority));
                float elapsed = 0f;

                while (elapsed < arguments.Duration && NetworkService.IsRunning)
                {
                    float deltaTime = node.Step();
                    elapsed += deltaTime;

                    NetworkFactory.CollectModels(cubes);

                    for (int i = 0; i < cubes.Count; i++)
                    {
                        if (NetworkFactory.TryGetNetworkID(cubes[i], out uint networkID) && NetworkAuthority.IsLocalAuthority(networkID))
                            cubes[i].Move(CUBE_SPEED * deltaTime);
                    }
                }

                EventBus.UnSubscribe<PeerAdmittedEvent>(OnPeerAdmitted);
                Console.WriteLine("[server] finished");
            }
        }

        private void OnPeerAdmitted(in PeerAdmittedEvent peerAdmittedEvent)
        {
            if (arguments.Authority == "client" || peerAdmittedEvent.role != (int)PeerRole.Player)
                return;

            uint networkID = NetworkFactory.Spawn(LabCubeModel.TYPE_ID, peerAdmittedEvent.clientID);

            if (NetworkFactory.TryGetModel(networkID, out object model))
                ((LabCubeModel)model).SetLabel($"cube for {peerAdmittedEvent.name}");
        }

        private string StartEmptyBanFile()
        {
            string banFilePath = Path.Combine(Path.GetTempPath(), $"{BAN_FILE_NAME_PREFIX}{arguments.Port}{BAN_FILE_EXTENSION}");

            if (File.Exists(banFilePath))
                File.Delete(banFilePath);

            return banFilePath;
        }
    }
}
