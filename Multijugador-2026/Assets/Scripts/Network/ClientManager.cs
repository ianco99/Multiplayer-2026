using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using Network.interfaces;
using Network.Messages;
using Network.Messages.Handlers;
using Network.packets;
using Network.Packets;
using UnityEngine;

namespace Network
{
    internal sealed class ClientManager : MonoBehaviourSingleton<ClientManager>, IReceiveData
    {
        [SerializeField] private GameObject playerObject;
        public bool initialized = false;
        public Action<byte[], IPEndPoint> OnReceiveEvent;
        private const string ElseConnectionMessageData = "Client connection";
        private const string OwnConnectionMessageData = "Your connection";
        private readonly byte[] _connectionMessage = System.Text.Encoding.UTF8.GetBytes("Client connection");
        private readonly Dictionary<int, GameObject> _idToObj = new Dictionary<int, GameObject>();

        private Dictionary<int, Client> _clients = new Dictionary<int, Client>();

        private readonly Dictionary<PacketType, IMessageHandler> _messageHandlers =
            new Dictionary<PacketType, IMessageHandler>();

        private readonly Dictionary<PacketMetadata, IMetadataHandler> _metadataHandlers =
            new Dictionary<PacketMetadata, IMetadataHandler>();

        private int MyID = -1;
        private string MyName = null;
        public IPAddress IPAddress { get; private set; }
        public DateTime lastPong;

        public int port { get; private set; }

        private UdpConnection _connection;

        TaskScheduler TaskScheduler => ServiceProvider.Instance.GetService<TaskScheduler>();
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private NetworkPacket packetToRead;


        //TODO: Message pool
        public void StartClient(IPAddress ip, int port)
        {
            this.port = port;
            this.IPAddress = ip;

            _connection = new UdpConnection(ip, port, this);
            initialized = true;

            //Message Handlers
            _messageHandlers.Add(PacketType.HandshakeAcknowledge,
                new HandShakeAcknowledgeHandler(ref _clients, ref MyID, ref MyName));
            _messageHandlers.Add(PacketType.AddClient, new AddClientHandler());
            _messageHandlers.Add(PacketType.Pong, new PongHandler());

            //Metadata Handlers
            _metadataHandlers.Add(PacketMetadata.Critical, new CriticalPacketHandler());
            _metadataHandlers.Add(PacketMetadata.Important, new ImportantPacketHandler());
            _metadataHandlers.Add(PacketMetadata.Sortable, new SortableHandler(ref _clients));
            _metadataHandlers.Add(PacketMetadata.Simple, new SimpleHandler());
            _metadataHandlers.Add(PacketMetadata.ImportantSortable, new ImportantSortablePacketHandler());

            lastPong = DateTime.UtcNow;

            TaskScheduler.Schedule(PingCallback, 0.1f);
        }

        public void OnReceiveData(byte[] data, IPEndPoint ipEndpoint)
        {
            HandleReceivedData(data, ipEndpoint);

            if (OnReceiveEvent != null)
                OnReceiveEvent.Invoke(data, ipEndpoint);
        }

        public void HandleReceivedData(byte[] data, IPEndPoint ip)
        {
            packetToRead = NetworkPacket.DeserializePacket(data);

            //PacketHandler.HandlePacket(data);

            IMessage message = PacketHandler.GetMessage(packetToRead.packetType, packetToRead.payload);

            //message.LogData();

            //_messageHandlers[message.GetMessageType()].Handle(message, ip);
        }


        public void SendToServer(byte[] data)
        {
            _connection.Send(data);
        }

        public void SendFirstToServer(string clientName)
        {
            NetworkPacket packet = new NetworkPacket(true, PacketType.HandshakeClient, PacketMetadata.Critical, 10, 0,
                10, Encoding.UTF8.GetBytes(clientName), 0, 0);

            _connection.Send(packet.SerializePacket());
        }

        void Update()
        {
            // Flush the data in main thread
            if (_connection != null)
            {
                _connection.FlushReceiveData();

                PacketMetadata data;
                if (Input.GetKeyDown(KeyCode.Alpha1))
                {
                    Debug.Log("te creo");
                    data = PacketMetadata.Simple;
                    NetworkPacket packet = new NetworkPacket(false, PacketType.HandshakeAcknowledge, data, 0, 0, 20,
                        new byte[0], 0, 0);
                    SendToServer(packet.SerializePacket(new byte[0]));
                }

                if (Input.GetKeyDown(KeyCode.Alpha2))
                {
                    data = PacketMetadata.Critical;
                    NetworkPacket packet = new NetworkPacket(false, PacketType.HandshakeAcknowledge, data, 0, 0, 20,
                        new byte[0], 0, 0);
                    SendToServer(packet.SerializePacket(new byte[0]));
                }

                if (Input.GetKeyDown(KeyCode.Alpha3))
                {
                    data = PacketMetadata.Important;
                    NetworkPacket packet = new NetworkPacket(false, PacketType.HandshakeAcknowledge, data, 0, 0, 20,
                        new byte[0], 0, 0);
                    SendToServer(packet.SerializePacket(new byte[0]));
                }

                if (Input.GetKeyDown(KeyCode.Alpha4))
                {
                    data = PacketMetadata.Sortable;
                    NetworkPacket packet = new NetworkPacket(isPacketEncrypted: false, PacketType.Ping, data,
                        packetId: 5, 0, 20, new byte[0], 0, 0);
                    SendToServer(packet.SerializePacket(new byte[0]));
                }

                if (Input.GetKeyDown(KeyCode.Alpha5))
                {
                    data = PacketMetadata.Sortable;
                    NetworkPacket packet =
                        new NetworkPacket(false, PacketType.Ping, data, 10, 0, 20, new byte[0], 0, 0);
                    SendToServer(packet.SerializePacket(new byte[0]));
                }

                ServiceProvider.Instance.GetService<TaskScheduler>().Tick(Time.deltaTime);
            }
        }

        private void PingCallback()
        {
            NetPing netPing = new NetPing(DateTime.UtcNow.ToBinary());
            _connection.Send(netPing.Serialize());

            TaskScheduler.Schedule(PingCallback, 0.1f);
        }

        private void SendDisconnectNotify()
        {
            NetworkPacket packet = new NetworkPacket(false, PacketType.DisconnectNotify, PacketMetadata.Critical, 0,
                MyID, 0, new byte[0] { }, 0, 0);
            
            _connection.Send(packet.SerializePacket());
        }

        private void OnDestroy()
        {
            if (_connection != null)
            {
                SendDisconnectNotify();
                _connection?.Close();
            }
        }
    }
}