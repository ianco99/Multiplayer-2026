using NetBanana.Events;
using ianco99.ToolBox.DataFlow;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using NetBanana.Entities;
using NetBanana.Logs;
using NetBanana.Messages;
using NetBanana.Messages.ArchitecturalTypes;
using NetBanana.Messages.Handlers;
using NetBanana.Packets;
using NetBanana.Reflection;
using NetBanana.Security;
using System;
using System.Collections.Generic;
using System.Net;
using System.Numerics;
using System.Reflection;

namespace NetBanana.BaseDLL
{
    public sealed class NetworkService : IService, ITickable, IReceiveData, IInitable, IDisposable
    {
        public bool IsPersistance => true;

        ServerManager ServerManager => ServiceProvider.Instance.GetService<ServerManager>();
        ClientManager ClientManager => ServiceProvider.Instance.GetService<ClientManager>();
        PacketFactory PacketFactory => ServiceProvider.Instance.GetService<PacketFactory>();
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        NetworkEntityFactory NetworkEntityFactory => ServiceProvider.Instance.GetService<NetworkEntityFactory>();

        public bool IsServer = false;
        public NetworkAuthorityMode AuthorityMode = NetworkAuthorityMode.ClientAuthoritative;
        public long RandSeed = 0;

        private UdpConnection _connection;

        private const float MAX_TIMEOUT_SECONDS = 3000f;

        private const int SERVER_PEER_ID = -1;
        private const int UNRESOLVED_RECIPIENT_ID = int.MinValue;

        public Dictionary<int, Client> Connections = new Dictionary<int, Client>();
        public readonly Dictionary<IPEndPoint, int> _ipToId = new Dictionary<IPEndPoint, int>();

        private bool _relayMode = false;
        private readonly HashSet<int> _nonForwardablePacketTypes = new HashSet<int>
        {
            -1,
            0,
            1,
            10,
            30,
            40,
            41,
            50,
            51,
            52,
            60,
            101,
            102,
            110,
            120,
        };

        public void EnableRelayMode()
        {
            _relayMode = true;
            AuthorityMode = NetworkAuthorityMode.ClientAuthoritative;
        }
        public bool IsRelayMode => _relayMode;

        public NetworkPacket CurrentlyHandlingPacket;

        private Dictionary<PacketType, IMessageHandler> _messageHandlers;

        private List<Client> _clientsToRemove = new List<Client>();

        private NetworkPacket packetToRead;

        public DateTime lastPing;

        public void StartClient(IPAddress ip, int port, string name, NetworkAuthorityMode mode = NetworkAuthorityMode.ClientAuthoritative)
        {
            TeardownConnection();

            IsServer = false;
            AuthorityMode = mode;
            _connection = new UdpConnection(ip, port, this);

            ServiceProvider.Instance.AddService<ClientManager>(new ClientManager());

            InitializeConnection();

            packetToRead = PacketFactory.BuildHandshakeClient(name);
            SendToServer(packetToRead);
        }

        public void StartServer(int port)
        {
            StartServer(port, NetworkAuthorityMode.ClientAuthoritative);
        }

        public void StartServer(int port, NetworkAuthorityMode mode)
        {
            TeardownConnection();

            IsServer = true;
            AuthorityMode = mode;
            _connection = new UdpConnection(port, this);

            RandSeed = DateTime.UtcNow.Millisecond;
            NetBananaConsole.Error(RandSeed.ToString());

            ServiceProvider.Instance.AddService<ServerManager>(new ServerManager());
            ServiceProvider.Instance.AddService<NetworkRandomRegistry>(new NetworkRandomRegistry());

            InitializeConnection();

            lastPing = DateTime.UtcNow;
        }

        private void InitializeConnection()
        {
            ServiceProvider.Instance.AddService<NetworkRandomRegistry>(new NetworkRandomRegistry());
            PacketHandler.Init();

            InitializeMetadataHandlers();
        }

        public void Init()
        {
            ServiceProvider.Instance.AddService<TaskerScheduler>(new TaskerScheduler());
            ServiceProvider.Instance.AddService<EventBus>(new EventBus());
            ServiceProvider.Instance.AddService<PacketFactory>(new PacketFactory());
            ServiceProvider.Instance.AddService<NetworkEntityFactory>(new NetworkEntityFactory());
            ServiceProvider.Instance.AddService<NetworkEntityRegistry>(new NetworkEntityRegistry());
            ServiceProvider.Instance.AddService<SnapshotTaker>(new SnapshotTaker());
            ServiceProvider.Instance.AddService<RPCMapper>(new RPCMapper());
        }

        public void LateInit()
        {
            _messageHandlers = new Dictionary<PacketType, IMessageHandler>()
            {
                { PacketType.AddClient, new AddClientHandler() },
                { PacketType.HandshakeClient, new HandShakeHandler() },
                { PacketType.HandshakeServer, new HandShakeAcknowledgeHandler() },
                { PacketType.Ping, new PingHandler() },
                { PacketType.Pong, new PongHandler() },
                { PacketType.MatchRequest, new MatchRequestHandler() },
                { PacketType.MatchRequestRejected, new MatchRequestRejectedHandler() },
                { PacketType.ServerRedirect, new ServerRedirectHandler() },
                { PacketType.GameplayTest, new GameplayTestHandler() },
                { PacketType.DisconnectNotify, new DisconnectNotifyHandler() },
                { PacketType.DisconnectTimeout, new DisconnectTimeoutHandler() },
                { PacketType.MatchWinner, new MatchWinnerHandler() },
                { PacketType.GameStart, new GameStartHandler() },
                { PacketType.SpawnRequest, new SpawnRequestHandler() },
                { PacketType.SpawnApproval, new SpawnApprovalHandler() },
                { PacketType.DespawnRequest, new DespawnRequestHandler() },
                { PacketType.Despawn, new DespawnHandler() },
                { PacketType.ReplicateField, new ReplicateHandler() },
                { PacketType.RPCInvoke, new RPCInvokeHandler() },
                { PacketType.Chat, new ChatHandler() }
            };
        }

        private void InitializeMetadataHandlers()
        {
            EventBus.Subscribe<AcknowledgeImportantPacketEvent>(AcknowledgeImportantPacket);
            EventBus.Subscribe<SendAcknowledgeImportantSortablePacketEvent>(AcknowledgeImportantSortablePacket);
            EventBus.Subscribe<SendAcknowledgeCriticalPacketEvent>(AcknowledgeCriticalPacket);
            EventBus.Subscribe<SendAcknowledgeFirstCriticalPacketEvent>(AcknowledgeFirstCriticalPacket);
            EventBus.Subscribe<ExecutePacketEvent>(ExecutePacket);
        }

        private void TeardownMetadataHandlers()
        {
            EventBus.UnSubscribe<AcknowledgeImportantPacketEvent>(AcknowledgeImportantPacket);
            EventBus.UnSubscribe<SendAcknowledgeImportantSortablePacketEvent>(AcknowledgeImportantSortablePacket);
            EventBus.UnSubscribe<SendAcknowledgeCriticalPacketEvent>(AcknowledgeCriticalPacket);
            EventBus.UnSubscribe<SendAcknowledgeFirstCriticalPacketEvent>(AcknowledgeFirstCriticalPacket);
            EventBus.UnSubscribe<ExecutePacketEvent>(ExecutePacket);
        }

        private void TeardownConnection()
        {
            TeardownMetadataHandlers();
            PacketHandler.Teardown();

            _ipToId.Clear();
            Connections.Clear();

            if (ServiceProvider.Instance.ContainsService<ClientManager>())
            {
                ServiceProvider.Instance.GetService<ClientManager>().ClearKnownClients();
            }

            if (_connection != null)
            {
                _connection.Close();
                _connection = null;
            }
        }

        public void Tick(float deltaTime)
        {
            if (_connection != null)
            {
                _connection.FlushReceiveData();

                CheckLatency(deltaTime);

                ServiceProvider.Instance.GetService<TaskerScheduler>().Tick(deltaTime);
                ServiceProvider.Instance.GetService<SnapshotTaker>().Tick(deltaTime);

                if (ServiceProvider.Instance.ContainsService<ServerManager>())
                    ServerManager?.Tick(deltaTime);

                if (ServiceProvider.Instance.ContainsService<ClientManager>())
                    ClientManager?.Tick(deltaTime);
            }
        }

        private void CheckLatency(float deltaTime)
        {
            foreach (Client client in Connections.Values)
            {
                Connections[client.id].UpdatePingElapsed(deltaTime);

                if (Connections[client.id].lastPingElapsed > MAX_TIMEOUT_SECONDS)
                {
                    _clientsToRemove.Add(Connections[client.id]);
                }
            }

            for (int i = _clientsToRemove.Count - 1; i >= 0; i--)
            {
                _clientsToRemove.RemoveAt(i);
            }
        }

        private void AcknowledgeFirstCriticalPacket(
            in SendAcknowledgeFirstCriticalPacketEvent acknowledgeFirstCriticalPacketEvent)
        {
            NetBananaConsole.Log(
                $"ACKNOWLEDGING PACKET OF TYPE {acknowledgeFirstCriticalPacketEvent.netPacket.packetType} WITH ID {acknowledgeFirstCriticalPacketEvent.netPacket.packetId}");

            NetworkPacket netPacket = PacketFactory.BuildCriticalAcknowledge(
                acknowledgeFirstCriticalPacketEvent.netPacket.packetType,
                acknowledgeFirstCriticalPacketEvent.netPacket.packetId,
                MyClientId);

            if (IsServer)
                SendToConnection(netPacket, new IPEndPoint(new IPAddress(acknowledgeFirstCriticalPacketEvent.address), acknowledgeFirstCriticalPacketEvent.port));
            else
                SendToServer(netPacket);
        }

        private void AcknowledgeCriticalPacket(in SendAcknowledgeCriticalPacketEvent sendAcknowledgeCriticalPacketEvent)
        {
            NetBananaConsole.Log(
                $"ACKNOWLEDGING PACKET OF TYPE {sendAcknowledgeCriticalPacketEvent.netPacket.packetType} WITH ID {sendAcknowledgeCriticalPacketEvent.netPacket.packetId}");

            NetworkPacket netPacket = PacketFactory.BuildCriticalAcknowledge(
                sendAcknowledgeCriticalPacketEvent.netPacket.packetType,
                sendAcknowledgeCriticalPacketEvent.netPacket.packetId,
                MyClientId);

            if (!IsServer)
            {
                SendToServer(netPacket);
                return;
            }

            int senderId = sendAcknowledgeCriticalPacketEvent.netPacket.clientId;

            if (Connections.TryGetValue(senderId, out Client sender) && sender.ipEndPoint != null)
                SendToConnection(netPacket, sender.ipEndPoint);
            else
                NetBananaConsole.Error($"Cannot acknowledge critical packet, unknown sender clientId={senderId}");
        }

        private void AcknowledgeImportantSortablePacket(
            in SendAcknowledgeImportantSortablePacketEvent sendAcknowledgeImportantSortablePacketEvent)
        {
            NetBananaConsole.Log(
                $"ACKNOWLEDGING PACKET OF TYPE {sendAcknowledgeImportantSortablePacketEvent.packetType} WITH ID {sendAcknowledgeImportantSortablePacketEvent.packetID}");

            NetworkPacket netPacket = PacketFactory.BuildImportantSortableAcknowledge(
                sendAcknowledgeImportantSortablePacketEvent.packetType,
                sendAcknowledgeImportantSortablePacketEvent.packetID,
                sendAcknowledgeImportantSortablePacketEvent.clientId);

            if (IsServer)
                SendToConnection(netPacket, Connections[sendAcknowledgeImportantSortablePacketEvent.clientId].ipEndPoint);
            else
                SendToServer(netPacket);
        }

        private void AcknowledgeImportantPacket(in AcknowledgeImportantPacketEvent acknowledgeImportantPacketEvent)
        {
            NetworkPacket netPacket = PacketFactory.BuildImportantAcknowledge(
                acknowledgeImportantPacketEvent.packetType, acknowledgeImportantPacketEvent.packetID,
                acknowledgeImportantPacketEvent.clientId);

            if (IsServer)
                SendToConnection(netPacket, Connections[acknowledgeImportantPacketEvent.clientId].ipEndPoint);
            else
                SendToServer(netPacket);

            NetBananaConsole.Log("ACKNOWLEDGE PACKET");
        }

        private void ExecutePacket(in ExecutePacketEvent packetEvent)
        {
            IMessage message =
                PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

            message.LogData();

            IPAddress IpAddress = new IPAddress(packetEvent.address);
            IPEndPoint ipEndPoint = new IPEndPoint(IpAddress, packetEvent.port);

            NetworkPacket effectivePacket = packetEvent.netPacket;
            if (IsServer
                && ServiceProvider.Instance.ContainsService<ServerManager>()
                && ServerManager._ipToId.TryGetValue(ipEndPoint, out int resolvedId))
            {
                effectivePacket.clientId = resolvedId;
            }

            CurrentlyHandlingPacket = effectivePacket;

            if (packetEvent.netPacket.packetType.Value > PacketType.ReplicateField.Value && packetEvent.netPacket.packetType.Value < PacketType.ReplicateEnd.Value)
            {
                _messageHandlers[PacketType.ReplicateField].Handle(message, ipEndPoint);
            }
            else if (_messageHandlers.ContainsKey(packetEvent.netPacket.packetType))
            {
                _messageHandlers[packetEvent.netPacket.packetType].Handle(message, ipEndPoint);
            }

            //TODO: change access to raise method to init. It should only occur one time

            Type genericEventType = typeof(ProcessPacketEvent<>).MakeGenericType(message.GetType());

            MethodInfo raiseMethod = typeof(EventBus)
                .GetMethod("Raise", BindingFlags.Public | BindingFlags.Instance)
                .MakeGenericMethod(genericEventType);

            raiseMethod.Invoke(EventBus, new object[] { new object[] { message, effectivePacket } });

            NetBananaConsole.Log("EXECUTED PACKET");
        }

        private void RelayForward(NetworkPacket packet, IPEndPoint senderIp)
        {
            NetBananaConsole.Log("I'M RELATYING IT");
            BroadcastExcept(packet, packet.clientId);

            if (!packet.packetMetadata.HasFlag(PacketMetadata.Acknowledge))
            {
                if (packet.packetMetadata.HasFlag(PacketMetadata.Critical))
                {
                    NetworkPacket ack = PacketFactory.BuildCriticalAcknowledge(packet.packetType, packet.packetId, packet.clientId);
                    SendToConnection(ack, senderIp);
                }
                else if (packet.packetMetadata.HasFlag(PacketMetadata.Important) && packet.packetMetadata.HasFlag(PacketMetadata.Sortable))
                {
                    NetworkPacket ack = PacketFactory.BuildImportantSortableAcknowledge(packet.packetType, packet.packetId, packet.clientId);
                    SendToConnection(ack, senderIp);
                }
                else if (packet.packetMetadata.HasFlag(PacketMetadata.Important))
                {
                    NetworkPacket ack = PacketFactory.BuildImportantAcknowledge(packet.packetType, packet.packetId, packet.clientId);
                    SendToConnection(ack, senderIp);
                }
            }
        }

        public void SendToConnection(NetworkPacket packet, IPEndPoint ip)
        {
            if (_connection == null) return;

            _connection.Send(packet.SerializePacket(), ip);

            RegisterCriticalSend(packet, ResolveRecipientId(ip));
        }

        public void SendToServer(NetworkPacket packet)
        {
            if (_connection == null) return;

            _connection.Send(packet.SerializePacket());

            RegisterCriticalSend(packet, SERVER_PEER_ID);
        }

        public void ResendCriticalPacket(NetworkPacket packet, int recipientId)
        {
            if (!IsServer)
            {
                _connection.Send(packet.SerializePacket());
                return;
            }

            if (Connections.TryGetValue(recipientId, out Client client) && client.ipEndPoint != null)
                _connection.Send(packet.SerializePacket(), client.ipEndPoint);
        }

        private void RegisterCriticalSend(NetworkPacket packet, int recipientId)
        {
            if (recipientId == UNRESOLVED_RECIPIENT_ID)
                return;

            if (!packet.packetMetadata.HasFlag(PacketMetadata.Critical))
                return;

            if (packet.packetMetadata.HasFlag(PacketMetadata.Acknowledge))
                return;

            EventBus.Raise<SentCriticalPacketEvent>(packet, recipientId);
        }

        private int ResolveRecipientId(IPEndPoint ip)
        {
            foreach (KeyValuePair<int, Client> connection in Connections)
            {
                if (connection.Value.ipEndPoint != null && connection.Value.ipEndPoint.Equals(ip))
                    return connection.Key;
            }

            return UNRESOLVED_RECIPIENT_ID;
        }

        public void StartClientOnGameServer(IPAddress ip, int port, string name, NetworkAuthorityMode mode = NetworkAuthorityMode.ClientAuthoritative)
        {
            TeardownConnection();

            IsServer = false;
            AuthorityMode = mode;
            _connection = new UdpConnection(ip, port, this);
            ServiceProvider.Instance.AddService<ClientManager>(new ClientManager());
            InitializeConnection();
            NetworkPacket handshake = PacketFactory.BuildHandshakeClient(name);
            SendToServer(handshake);
        }

        public void SendServerRedirect(IPAddress address, int port, int clientId, IPEndPoint to)
        {
            NetworkPacket packet = PacketFactory.BuildServerRedirect(address, port, clientId);
            SendToConnection(packet, to);
        }

        public void SendMatchRequestRejected(string reason, int clientId, IPEndPoint to)
        {
            NetworkPacket packet = PacketFactory.BuildMatchRequestRejected(reason, clientId);
            SendToConnection(packet, to);
        }

        public void SendCommandRequest(int commandId, byte[] args, PacketMetadata metadata)
        {
            if (IsServer)
            {
                NetBananaConsole.Error("Tried to send a command request while being server!");
                return;
            }

            NetworkPacket packet = PacketFactory.BuildCommandRequest(MyClientId, commandId, args, metadata);
            SendToServer(packet);
        }

        public void RejectCommand(int commandId, string reason, int requesterClientId)
        {
            if (!IsServer)
            {
                NetBananaConsole.Error("Tried to reject a command while not being server!");
                return;
            }

            if (!Connections.TryGetValue(requesterClientId, out Client requester))
                return;

            NetworkPacket packet = PacketFactory.BuildCommandRejected(commandId, reason, requesterClientId);
            SendToConnection(packet, requester.ipEndPoint);
        }

        public void Broadcast(NetworkPacket packet)
        {
            using (var iterator = Connections.GetEnumerator())
            {
                while (iterator.MoveNext())
                {
                    SendToConnection(packet, iterator.Current.Value.ipEndPoint);
                }
            }
        }

        public void BroadcastExcept(NetworkPacket packet, int excludedClientId)
        {
            foreach (KeyValuePair<int, Client> kv in Connections)
            {
                if (kv.Key == excludedClientId) continue;
                if (kv.Value.ipEndPoint == null) continue;
                NetworkPacket copy = packet;
                if (!_relayMode) copy.clientId = -1;
                SendToConnection(copy, kv.Value.ipEndPoint);
            }
        }

        public void SendChat(string senderName, string text)
        {
            if (string.IsNullOrEmpty(text))
                return;

            if (IsServer)
            {
                RelayChat(MyClientId, senderName, text);
                return;
            }

            NetworkPacket packet = PacketFactory.BuildChat(MyClientId, senderName, text, MyClientId);
            SendToServer(packet);
        }

        public void RelayChat(int senderClientId, string senderName, string text)
        {
            NetBananaConsole.Log($"CHAT RELAY from clientId={senderClientId} \"{text}\"");

            foreach (KeyValuePair<int, Client> connection in Connections)
            {
                if (connection.Key == senderClientId) continue;
                if (connection.Value.ipEndPoint == null) continue;

                NetworkPacket packet = PacketFactory.BuildChat(senderClientId, senderName, text, SERVER_PEER_ID);
                SendToConnection(packet, connection.Value.ipEndPoint);
            }
        }

        public void RelayGameplayTest(PacketMetadata tier, int senderId, string text)
        {
            NetBananaConsole.Log($"RELAY [{tier}] from senderId={senderId} to {Connections.Count - 1} recipients");
            foreach (KeyValuePair<int, Client> kv in Connections)
            {
                if (kv.Key == senderId) continue;
                if (kv.Value.ipEndPoint == null) continue;
                NetBananaConsole.Log($"RELAY SEND [{tier}] to clientId={kv.Key} at {kv.Value.ipEndPoint}");
                NetworkPacket fwd = PacketFactory.BuildGameplayTest(tier, senderId, text, kv.Key);
                SendToConnection(fwd, kv.Value.ipEndPoint);
            }
        }

        public void SendGameplayTest(PacketMetadata tier, string text)
        {
            if (IsServer)
            {
                NetBananaConsole.Log($"SEND SERVER BROADCAST [{tier}] to {Connections.Count} clients");
                foreach (KeyValuePair<int, Client> kv in Connections)
                {
                    if (kv.Value.ipEndPoint == null) continue;
                    NetBananaConsole.Log($"SEND SERVER [{tier}] to clientId={kv.Key} at {kv.Value.ipEndPoint}");
                    NetworkPacket outgoing = PacketFactory.BuildGameplayTest(tier, -1, text, kv.Key);
                    SendToConnection(outgoing, kv.Value.ipEndPoint);
                }
                return;
            }

            int myId = ClientManager.MyID;
            NetBananaConsole.Log($"SEND CLIENT [{tier}] myId={myId} text=\"{text}\"");
            NetworkPacket clientPacket = PacketFactory.BuildGameplayTest(tier, -1, text, myId);
            SendToServer(clientPacket);
        }

        public void SimplePacket()
        {
            SendGameplayTest(PacketMetadata.Simple, $"test Simple {DateTime.UtcNow:HH:mm:ss.fff}");
        }

        public void SortablePacket()
        {
            SendGameplayTest(PacketMetadata.Sortable, $"test Sortable {DateTime.UtcNow:HH:mm:ss.fff}");
        }

        public void ImportantPacket()
        {
            SendGameplayTest(PacketMetadata.Important, $"test Important {DateTime.UtcNow:HH:mm:ss.fff}");
        }

        public void ImportantSortablePacket()
        {
            SendGameplayTest(PacketMetadata.ImportantSortable, $"test ImportantSortable {DateTime.UtcNow:HH:mm:ss.fff}");
        }

        public void CriticalPacket()
        {
            SendGameplayTest(PacketMetadata.Critical, $"test Critical {DateTime.UtcNow:HH:mm:ss.fff}");
        }

        public void CriticalEncryptedPacket()
        {
            SendGameplayTest(PacketMetadata.CriticalEncrypted, $"test CriticalEncrypted {DateTime.UtcNow:HH:mm:ss.fff}");
        }

        public void SpawnRequestPacket(int typeId, Vector3 spawnPosition, Quaternion spawnRotation)
        {
            if (!IsServer)
            {
                NetworkPacket packete = PacketFactory.BuildSpawnRequest(MyClientId, typeId, MyClientId, spawnPosition, spawnRotation);
                SendToServer(packete);
            }
            else
            {
                NetBananaConsole.Error("Tried to request spawn while being server!");
            }
        }

        public void ServerSpawn(int typeId, int entityOwner, Vector3 spawnPosition, Quaternion spawnRotation)
        {
            if (!IsServer)
            {
                NetBananaConsole.Error("Tried to spawn authoritatively while not being server!");
                return;
            }

            NetworkEntityFactory.CreateInstance(typeId, spawnPosition, spawnRotation, entityOwner);
        }

        public void SpawnApprovalPacket(int typeId, uint entityInstanceId, int entityOwner, Vector3 spawnPosition, Quaternion spawnRotation)
        {
            if (IsServer)
            {
                NetworkPacket packete = PacketFactory.BuildSpawnApproval(typeId, entityOwner, entityInstanceId, spawnPosition, spawnRotation);
                Broadcast(packete);

                NetSpawnApproval approval = new NetSpawnApproval(typeId, entityOwner, entityInstanceId, spawnPosition, spawnRotation);
                EventBus.Raise<ProcessPacketEvent<NetSpawnApproval>>(approval, packete);
            }
            else
            {
                NetBananaConsole.Error("Tried to approve spawn while not being server!");
            }
        }



        public void ReplicateValuePacket(List<int> path, object newValue, Type valueType, PacketMetadata metadata)
        {
            NetworkPacket packet = PacketFactory.BuildReplicate(path, newValue, valueType, metadata);

            if (IsServer)
                Broadcast(packet);
            else
                SendToServer(packet);
        }

        public void OnReceiveData(byte[] data, IPEndPoint ipEndpoint)
        {
            packetToRead = NetworkPacket.DeserializePacket(data);

            if (packetToRead.packetType == PacketType.CorruptedMessage)
            {
                NetBananaConsole.Error("Corrupted packet received and declined.");
                return;
            }

            if (!IsServer
                && packetToRead.clientId >= 0
                && !Connections.ContainsKey(packetToRead.clientId))
            {
                Connections.Add(packetToRead.clientId, new Client(ipEndpoint, packetToRead.clientId, 0f, "RelayedPeer"));
                NetBananaConsole.Error($"Registered relayed peer source clientId={packetToRead.clientId} via {ipEndpoint}");
            }

            bool isKnownClient = Connections.ContainsKey(packetToRead.clientId)
                && (!IsServer || packetToRead.clientId != -1);

            if (isKnownClient && IsServer && Connections.TryGetValue(packetToRead.clientId, out Client activeClient))
            {
                activeClient.lastPingElapsed = 0;
                activeClient.lastActivityElapsed = 0;
            }
            else if (!IsServer && Connections.TryGetValue(-1, out Client serverConnection))
            {
                serverConnection.lastPingElapsed = 0;
                serverConnection.lastActivityElapsed = 0;
            }

            if (packetToRead.packetMetadata != PacketMetadata.Simple || packetToRead.packetType != PacketType.Ping)
                NetBananaConsole.Log($"RECV {packetToRead.packetType} metadata={packetToRead.packetMetadata} clientId={packetToRead.clientId} from {ipEndpoint} route={(isKnownClient ? "KNOWN" : "FIRST")}");

            if (!isKnownClient)
            {
                PacketHandler.HandleFirstPacket(packetToRead, ipEndpoint);
            }
            else
            {
                if (IsServer && _relayMode
                    && AuthorityMode == NetworkAuthorityMode.ClientAuthoritative
                    && !_nonForwardablePacketTypes.Contains(packetToRead.packetType.Value)
                    && !packetToRead.packetMetadata.HasFlag(PacketMetadata.Acknowledge))
                {
                    RelayForward(packetToRead, ipEndpoint);
                    return;
                }
                PacketHandler.HandlePacket(packetToRead, ipEndpoint);
            }
        }

        public void AcknowledgeHandshake(IPEndPoint ip, int id)
        {
            NetworkPacket packet = PacketFactory.BuildHandshakeServer(ServerManager.Clients, id, RandSeed);
            SendToConnection(packet, ip);
        }

        public void RemoveClient(IPEndPoint ip, bool voluntarily = true)
        {
            if (IsServer)
            {
                if (_ipToId.ContainsKey(ip))
                {
                    int id = _ipToId[ip];
                    EventBus.Raise<DisconnectNotifyEvent>(voluntarily, id);
                    _ipToId.Remove(ip);
                    Connections.Remove(id);

                    

                    NetBananaConsole.Error($"REMOVED CLIENT BY DISCONNECTION. WAS IT VOLUNTARILY? {voluntarily}");
                }
            }
            else
            {
                EventBus.Raise<DisconnectNotifyEvent>(voluntarily, -1);
                _ipToId.Clear();
                Connections.Clear();
                _connection?.Close();
                _connection = null;
            }
        }

        public void BroadcastDisconnectTimeout(int disconnectedClientId)
        {
            NetworkPacket packet = PacketFactory.BuildDisconnectTimeout(disconnectedClientId);
            Broadcast(packet);
        }

        public void BroadcastMatchWinner(int winnerClientId)
        {
            NetworkPacket packet = PacketFactory.BuildMatchWinner(winnerClientId);
            Broadcast(packet);
        }

        public NetworkPacket CustomPacket(PacketType packetType, PacketMetadata metadata, int clientId, byte[] payload)
        {
            return PacketFactory.GetCustomPacket(packetType, metadata, clientId, payload);
        }

        public void SendRPCInvoke(List<int> path, int rpcId, byte[] args, PacketMetadata metadata)
        {
            NetworkPacket packet = PacketFactory.BuildRPCInvoke(path, rpcId, args, metadata);

            if (IsServer)
                Broadcast(packet);
            else
                SendToServer(packet);
        }

        public int MyClientId => IsServer ? -1 : ClientManager.MyID;

        public bool CanOriginateSync(int rootOwnerId)
        {
            if (AuthorityMode == NetworkAuthorityMode.ServerAuthoritative)
                return IsServer;

            return !IsServer && rootOwnerId == MyClientId;
        }

        public bool CanApplySync(int rootOwnerId, int sourceClientId)
        {
            if (AuthorityMode == NetworkAuthorityMode.ServerAuthoritative)
                return !IsServer && sourceClientId == -1;

            return rootOwnerId != MyClientId;
        }

        public void SendGameStart()
        {
            NetworkPacket packet = PacketFactory.BuildGameStart();
            Broadcast(packet);

            EventBus.Raise<ProcessPacketEvent<NetGameStart>>(new NetGameStart(), packet);
        }

        public void SendMatchRequest(string name, int trackId)
        {
            NetworkPacket packet = PacketFactory.BuildMatchRequest(name, trackId, AuthorityMode);
            SendToServer(packet);
        }

        public void MouseGridInputPacket(int mouseClick, int mouseX, int mouseY)
        {
            NetworkPacket packet = PacketFactory.BuildMouseGridInput(mouseClick, mouseX, mouseY);
            SendToServer(packet);
        }

        //LEAN MIRA ESTO
        public void RegisterPacketType(int id, IMessage prototype, IMessageHandler handler)
        {
            PacketType packetType = new PacketType(id);
            PacketHandler.RegisterMessage(packetType, prototype);
            _messageHandlers[packetType] = handler;
        }

        public void UnregisterPacketType(int id)
        {
            PacketType packetType = new PacketType(id);
            PacketHandler.UnregisterMessage(packetType);
            _messageHandlers.Remove(packetType);
        }

        public void Dispose()
        {
            SendDisconnectNotify();

            _ipToId.Clear();
            Connections.Clear();
            _connection?.Close();
            _connection = null;
        }

        private void SendDisconnectNotify()
        {
            if (_connection != null)
            {
                if (!IsServer)
                {
                    int MyID = ClientManager.MyID;
                    NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.DisconnectNotify,
                        PacketMetadata.Simple,
                        MyID, Array.Empty<byte>());

                    SendToServer(packet);
                }
                else
                {
                    int MyID = 0;

                    NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.DisconnectNotify,
                        PacketMetadata.Critical,
                        MyID, Array.Empty<byte>());

                    Broadcast(packet);
                }
            }
        }
    }
}
