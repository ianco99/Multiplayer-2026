using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using Network;
using Network.Messages;
using Network.Messages.Handlers;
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

public class ServerManager : MonoBehaviourSingleton<ServerManager>, IReceiveData
{
    private const float MAX_TIMEOUT_MILISECONDS = 3f;  //in seconds

    [SerializeField] private GameObject playerObject;
    private const string ConnectionMessageData = "Client connection";
    private const string OwnConnectionMessageData = "Your connection";
    private readonly byte[] _connectionMessage = Encoding.UTF8.GetBytes(ConnectionMessageData);
    private readonly byte[] _ownConnectionMessage = Encoding.UTF8.GetBytes(OwnConnectionMessageData);

    public IPAddress IPAddress { get; private set; }

    public int Port { get; private set; }

    public bool initialized = false;

    public int timeOut = 30;

    public Action<byte[], IPEndPoint> OnReceiveEvent;

    public DateTime lastPing;

    private UdpConnection _connection;

    public readonly Dictionary<int, Client> _clients = new Dictionary<int, Client>();
    public readonly Dictionary<IPEndPoint, int> _ipToId = new Dictionary<IPEndPoint, int>();
    private readonly Dictionary<int, GameObject> _idToObj = new Dictionary<int, GameObject>();

    private readonly Dictionary<PacketType, IMessageHandler> _messageHandlers =
        new Dictionary<PacketType, IMessageHandler>();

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

        lastPing = DateTime.UtcNow;

        ServiceProvider.Instance.AddService<EventBus>(new EventBus());
        ServiceProvider.Instance.AddService<TaskScheduler>(new TaskScheduler());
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

            //AcknowledgeHandshake(ip, id);

            //NotifyClients(id, clientName);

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
        NetHandshakeAcknowledge acknowledge = new NetHandshakeAcknowledge(_clients, id);

        SendToClient(acknowledge.Serialize(), ip);
    }

    private void NotifyClients(int id, string clientName)
    {
        NetAddClient addClient = new NetAddClient(id, clientName);
        Broadcast(addClient.Serialize());
    }


    public void OnReceiveData(byte[] data, IPEndPoint ip)
    {
        HandleReceivedData(data, ip);

        if (OnReceiveEvent != null)
            OnReceiveEvent.Invoke(data, ip);
    }

    private void HandleReceivedData(byte[] data, IPEndPoint ip)
    {
        NetworkPacket packetToRead = NetworkPacket.DeserializePacket(data);

        PacketHandler.HandlePacket(data);

        IMessage message = PacketHandler.GetMessage(packetToRead.packetType, packetToRead.payload);

        message.LogData();

        _messageHandlers[message.GetMessageType()].Handle(message, ip);

    }

    private void CheckLatency()
    {
        foreach (Client client in _clients.Values)
        {
            _clients[client.id].UpdatePingElapsed(Time.deltaTime);

            if (_clients[client.id].lastPingElapsed > MAX_TIMEOUT_MILISECONDS)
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

    public void SendToClient(byte[] data, IPEndPoint ip)
    {
        _connection.Send(data, ip);
    }

    public void Broadcast(byte[] data)
    {

        using (var iterator = _clients.GetEnumerator())
        {
            while (iterator.MoveNext())
            {
                SendToClient(data, iterator.Current.Value.ipEndPoint);
            }
        }
    }

    void Update()
    {
        // Flush the data in main thread
        if (_connection != null)
        {
            PacketMetadata data;
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                Debug.Log("te creo");
                data = PacketMetadata.Simple;
                NetworkPacket packet = new NetworkPacket(false, PacketType.HandshakeAcknowledge, data, 0, 0, 20, new byte[0], 0, 0);
                ServerManager.Instance.Broadcast(packet.SerializePacket(new byte[0]));
            }
            if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                data = PacketMetadata.Critical;
                NetworkPacket packet = new NetworkPacket(false, PacketType.HandshakeAcknowledge, data, 0, 0, 20, new byte[0], 0, 0);
                ServerManager.Instance.Broadcast(packet.SerializePacket(new byte[0]));
            }
            if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                data = PacketMetadata.Important;
                NetworkPacket packet = new NetworkPacket(false, PacketType.HandshakeAcknowledge, data, 0, 0, 20, new byte[0], 0, 0);
                ServerManager.Instance.Broadcast(packet.SerializePacket(new byte[0]));
            }
            if (Input.GetKeyDown(KeyCode.Alpha4))
            {
                data = PacketMetadata.Sortable;
                NetworkPacket packet = new NetworkPacket(false, PacketType.HandshakeAcknowledge, data, 0, 0, 20, new byte[0], 0, 0);
                ServerManager.Instance.Broadcast(packet.SerializePacket(new byte[0]));
            }
            if (Input.GetKeyDown(KeyCode.Alpha5))
            {
                data = PacketMetadata.ImportantSortable;
                NetworkPacket packet = new NetworkPacket(false, PacketType.HandshakeAcknowledge, data, 0, 0, 20, new byte[0], 0, 0);
                ServerManager.Instance.Broadcast(packet.SerializePacket(new byte[0]));
            }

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