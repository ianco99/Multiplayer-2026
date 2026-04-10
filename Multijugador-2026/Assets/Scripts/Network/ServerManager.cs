using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using Network;
using Network.Events;
using Network.interfaces;
using Network.Messages;
using Network.Messages.Handlers;
using Network.packets;
using Network.Packets;
using UnityEngine;

public class Client
{
    public float timeStamp;
    public int id;
    public string name;
    public IPEndPoint ipEndPoint;
    public DateTime lastPing;
    public float lastPingElapsed;

    //Server constructor
    public Client(IPEndPoint ipEndPoint, int id, float timeStamp, string name)
    {
        this.timeStamp = timeStamp;
        this.id = id;
        this.ipEndPoint = ipEndPoint;
        this.name = name;
        lastPing = DateTime.UtcNow;
        lastPingElapsed = 0;
    }

    //Client constructor
    public Client(int id, string name)
    {
        this.id = id;
        this.name = name;
        timeStamp = 0;
        ipEndPoint = null;
        lastPing = DateTime.UtcNow;
        lastPingElapsed = 0;
    }

    public void UpdatePing(DateTime lastPing)
    {
        this.lastPing = lastPing;
    }

    public void UpdatePingElapsed(float count)
    {
        lastPingElapsed += count;
    }
}

internal class ServerManager : MonoBehaviourSingleton<ServerManager>, IReceiveData
{
    EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
    PacketFactory PacketFactory => ServiceProvider.Instance.GetService<PacketFactory>();

    private const float MAX_TIMEOUT_SECONDS = 3000f; //in seconds

    [SerializeField] private GameObject playerObject;

    public IPAddress IPAddress { get; private set; }

    public int Port { get; private set; }

    public bool initialized = false;

    public int timeOut = 30;

    public Action<byte[], IPEndPoint> OnReceiveEvent;

    //TODO: Last ping for each client
    public DateTime lastPing;

    private UdpConnection _connection;

    public Dictionary<int, Client> _clients = new Dictionary<int, Client>();
    public readonly Dictionary<IPEndPoint, int> _ipToId = new Dictionary<IPEndPoint, int>();
    private readonly Dictionary<int, GameObject> _idToObj = new Dictionary<int, GameObject>();

    private readonly Dictionary<PacketType, IMessageHandler> _messageHandlers =
        new Dictionary<PacketType, IMessageHandler>();

    private readonly Dictionary<PacketMetadata, IMetadataHandler> _metadataHandlers =
        new Dictionary<PacketMetadata, IMetadataHandler>();

    private List<Client> _clientsToRemove = new List<Client>();

    private int _clientId = 0; // This id should be generated during first handshake

    public void StartServer(int port)
    {
        this.Port = port;
        _connection = new UdpConnection(port, this);
        initialized = true;

        _messageHandlers.Add(PacketType.HandshakeClient, new HandShakeHandler(AddClient));
        _messageHandlers.Add(PacketType.Ping, new PingHandler());
        _messageHandlers.Add(PacketType.DisconnectNotify, new DisconnectNotifyHandler());

        //Metadata Handlers
        _metadataHandlers.Add(PacketMetadata.Critical, new CriticalPacketHandler());
        _metadataHandlers.Add(PacketMetadata.Important, new ImportantPacketHandler());
        _metadataHandlers.Add(PacketMetadata.Sortable, new SortablePacketHandler(ref _clients));
        _metadataHandlers.Add(PacketMetadata.Simple, new SimplePacketHandler());
        _metadataHandlers.Add(PacketMetadata.ImportantSortable, new ImportantSortablePacketHandler());

        EventBus.Subscribe<AcceptSimplePacketEvent>(ExecutePacket);
        EventBus.Subscribe<AcceptSortablePacketEvent>(ExecutePacket);

        EventBus.Subscribe<ExecuteImportantPacketEvent>(ExecutePacket);
        EventBus.Subscribe<AcknowledgeImportantPacketEvent>(AcknowledgeImportantPacket);
        
        EventBus.Subscribe<ExecuteImportantSortablePacketEvent>(ExecutePacket);
        EventBus.Subscribe<AcknowledgeImportantSortablePacketEvent>(AcknowledgeImportantSortablePacket);
        
        EventBus.Subscribe<ExecuteCriticalPacketEvent>(ExecutePacket);
        EventBus.Subscribe<AcknowledgeCriticalPacketEvent>(AcknowledgeCriticalPacket);
        
        EventBus.Subscribe<AcknowledgeFirstCriticalPacketEvent>(AcknowledgeFirstCriticalPacket);
        EventBus.Subscribe<ExecuteFirstCriticalPacketEvent>(ExecuteFirstPacket);
        
        lastPing = DateTime.UtcNow;
    }

    private void AcknowledgeFirstCriticalPacket(in AcknowledgeFirstCriticalPacketEvent acknowledgeFirstCriticalPacketEvent)
    {
        Debug.Log($"ACKNOWLEDGING PACKET OF TYPE {acknowledgeFirstCriticalPacketEvent.netPacket.packetType} WITH ID {acknowledgeFirstCriticalPacketEvent.netPacket.packetId}");

        NetworkPacket netPacket = PacketFactory.BuildCriticalAcknowledge(acknowledgeFirstCriticalPacketEvent.netPacket.packetType, acknowledgeFirstCriticalPacketEvent.netPacket.packetId, acknowledgeFirstCriticalPacketEvent.netPacket.clientId);

        SendToClient(netPacket, acknowledgeFirstCriticalPacketEvent.ipEndPoint);
    }

    private void AcknowledgeCriticalPacket(in AcknowledgeCriticalPacketEvent acknowledgeCriticalPacketEvent)
    {
        Debug.Log($"ACKNOWLEDGING PACKET OF TYPE {acknowledgeCriticalPacketEvent.packetType} WITH ID {acknowledgeCriticalPacketEvent.packetID}");

        NetworkPacket netPacket = PacketFactory.BuildCriticalAcknowledge(acknowledgeCriticalPacketEvent.packetType, acknowledgeCriticalPacketEvent.packetID, acknowledgeCriticalPacketEvent.clientId);

        SendToClient(netPacket, _clients[acknowledgeCriticalPacketEvent.clientId].ipEndPoint);
    }

    private void AcknowledgeImportantSortablePacket(in AcknowledgeImportantSortablePacketEvent acknowledgeImportantSortablePacketEvent)
    {
        Debug.Log($"ACKNOWLEDGING PACKET OF TYPE {acknowledgeImportantSortablePacketEvent.packetType} WITH ID {acknowledgeImportantSortablePacketEvent.packetID}");

        NetworkPacket netPacket = PacketFactory.BuildImportantSortableAcknowledge(acknowledgeImportantSortablePacketEvent.packetType, acknowledgeImportantSortablePacketEvent.packetID, acknowledgeImportantSortablePacketEvent.clientId);

        SendToClient(netPacket, _clients[acknowledgeImportantSortablePacketEvent.clientId].ipEndPoint);
    }

    private void ExecutePacket(in ExecuteImportantSortablePacketEvent packetEvent)
    {
        Debug.Log($"EXECUTING PACKET OF TYPE {packetEvent.netPacket.packetType} WITH ID {packetEvent.netPacket.packetId}");

        IMessage message = PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

        message.LogData();

        _messageHandlers[packetEvent.netPacket.packetType]
            .Handle(message, _clients[packetEvent.netPacket.clientId].ipEndPoint);
    }

    private void AcknowledgeImportantPacket(in AcknowledgeImportantPacketEvent acknowledgeImportantPacketEvent)
    {
        NetworkPacket netPacket = PacketFactory.BuildImportantAcknowledge(acknowledgeImportantPacketEvent.packetType,acknowledgeImportantPacketEvent.packetID, acknowledgeImportantPacketEvent.clientId);
        
        SendToClient(netPacket, _clients[acknowledgeImportantPacketEvent.clientId].ipEndPoint);
        
        Debug.Log("ACKNOWLEDGE PACKET");
    }

    private void ExecutePacket(in ExecuteImportantPacketEvent packetEvent)
    {
        IMessage message = PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

        message.LogData();
        
        _messageHandlers[packetEvent.netPacket.packetType]
            .Handle(message, _clients[packetEvent.netPacket.clientId].ipEndPoint);

        Debug.Log("EXECUTED PACKET");
    }

    private void ExecutePacket(in AcceptSimplePacketEvent packetEvent)
    {
        IMessage message = PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

        message.LogData();
        
        _messageHandlers[packetEvent.netPacket.packetType]
            .Handle(message, _clients[packetEvent.netPacket.clientId].ipEndPoint);

        Debug.Log("EXECUTED PACKET");
    }

    void AddClient(string clientName, IPEndPoint ip)
    {
        if (!_ipToId.ContainsKey(ip))
        {
            Debug.Log("Adding client: " + clientName);

            int id = _clientId;
            _ipToId[ip] = _clientId;

            _clients.Add(_clientId, new Client(ip, id, Time.realtimeSinceStartup, clientName));

            _clientId++;

            AcknowledgeHandshake(ip, id);

            GameObject go = Instantiate(playerObject, null);
            go.transform.position = Vector3.zero;
            _idToObj.Add(id, go);

            Debug.Log($"CLIENT LIST:");

            foreach (Client client in _clients.Values)
            {
                Debug.Log($"{client.id} , {client.name}");
            }
        }
    }

    public void RemoveClient(IPEndPoint ip, bool voluntarily = true)
    {
        if (_ipToId.ContainsKey(ip))
        {
            int id = _ipToId[ip];
            _ipToId.Remove(ip);
            _clients.Remove(id);

            var gameObject = _idToObj[id];

            Destroy(gameObject);

            _idToObj.Remove(id);

            Debug.LogWarning($"REMOVED CLIENT BY DISCONNECTION. WAS IT VOLUNTARILY? {voluntarily}");
        }
    }

    private void AcknowledgeHandshake(IPEndPoint ip, int id)
    {
        NetworkPacket packet = PacketFactory.BuildHandshakeServer(_clients, id);
        SendToClient(packet, ip);
    }

    private void NotifyClients(int id, string clientName)
    {
        NetAddClient addClient = new NetAddClient(id, clientName);
        //Broadcast(addClient);
    }


    public void OnReceiveData(byte[] data, IPEndPoint ip)
    {
        HandleReceivedData(data, ip);

        if (OnReceiveEvent != null)
            OnReceiveEvent.Invoke(data, ip);
    }

    private void HandleReceivedData(byte[] data, IPEndPoint ip)
    {
        if (_ipToId.ContainsKey(ip))
        {
            PacketHandler.HandlePacket(data);
        }
        else
        {
            PacketHandler.HandleFirstPacket(data, ip);
        }
    }

    private void ExecutePacket(in AcceptSortablePacketEvent packetEvent)
    {
        IMessage message = PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

        message.LogData();
        
        _messageHandlers[packetEvent.netPacket.packetType]
            .Handle(message, _clients[packetEvent.netPacket.clientId].ipEndPoint);

        Debug.Log("EXECUTED PACKET");
    }

    private void ExecutePacket(in ExecuteCriticalPacketEvent packetEvent)
    {
        Debug.Log($"EXECUTING PACKET OF TYPE {packetEvent.netPacket.packetType} WITH ID {packetEvent.netPacket.packetId}");

        IMessage message = PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

        message.LogData();
        
        _messageHandlers[packetEvent.netPacket.packetType]
            .Handle(message, _clients[packetEvent.netPacket.clientId].ipEndPoint);

        Debug.Log("EXECUTED PACKET");
    }

    private void ExecuteFirstPacket(in ExecuteFirstCriticalPacketEvent packetEvent)
    {
        IMessage message = PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

        message.LogData();
        
        _messageHandlers[packetEvent.netPacket.packetType].Handle(message, packetEvent.IPEndPoint);

        Debug.Log("EXECUTED PACKET");
    }

    private void CheckLatency()
    {
        foreach (Client client in _clients.Values)
        {
            _clients[client.id].UpdatePingElapsed(Time.deltaTime);

            if (_clients[client.id].lastPingElapsed > MAX_TIMEOUT_SECONDS)
            {
                _clientsToRemove.Add(_clients[client.id]);
            }
        }

        for (int i = _clientsToRemove.Count - 1; i >= 0; i--)
        {
            RemoveClient(_clientsToRemove[i].ipEndPoint, false);
            _clientsToRemove.RemoveAt(i);
        }
    }

    public void SendToClient(NetworkPacket packet, IPEndPoint ip)
    {
        _connection.Send(packet.SerializePacket(), ip);
    }

    public void Broadcast(NetworkPacket packet)
    {
        using (var iterator = _clients.GetEnumerator())
        {
            while (iterator.MoveNext())
            {
                SendToClient(packet, iterator.Current.Value.ipEndPoint);
            }
        }
    }

    void Update()
    {
        // Flush the data in main thread
        if (_connection != null)
        {
            _connection.FlushReceiveData();
            CheckLatency();
            ServiceProvider.Instance.GetService<TaskScheduler>().Tick(Time.deltaTime);
        }
    }

    private void OnDestroy()
    {
        _clients.Clear();

        _connection?.Close();

        initialized = false;
    }
}