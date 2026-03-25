using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using Network;
using Network.Messages;
using Network.Messages.Handlers;
using Unity.VisualScripting;
using UnityEngine;

public struct Client
{
    public float timeStamp;
    public int id;
    public string name;
    public IPEndPoint ipEndPoint;

    //Server constructor
    public Client(IPEndPoint ipEndPoint, int id, float timeStamp, string name)
    {
        this.timeStamp = timeStamp;
        this.id = id;
        this.ipEndPoint = ipEndPoint;
        this.name = name;
    }
    
    //Client constructor
    public Client(int id, string name)
    {
        this.id = id;
        this.name = name;
        timeStamp = 0;
        ipEndPoint = null;
    }
}

public class ServerManager : MonoBehaviourSingleton<ServerManager>, IReceiveData
{
    [SerializeField] private GameObject playerObject;
    private const string ConnectionMessageData = "Client connection";
    private const string OwnConnectionMessageData = "Your connection";
    private readonly byte[] _connectionMessage = System.Text.Encoding.UTF8.GetBytes(ConnectionMessageData);
    private readonly byte[] _ownConnectionMessage = System.Text.Encoding.UTF8.GetBytes(OwnConnectionMessageData);

    public IPAddress IPAddress { get; private set; }

    public int Port { get; private set; }

    public bool initialized = false;

    public int timeOut = 30;

    public Action<byte[], IPEndPoint> OnReceiveEvent;
    
    private UdpConnection _connection;

    private readonly Dictionary<int, Client> _clients = new Dictionary<int, Client>();
    private readonly Dictionary<IPEndPoint, int> _ipToId = new Dictionary<IPEndPoint, int>();
    private readonly Dictionary<int, GameObject> _idToObj = new Dictionary<int, GameObject>();

    private readonly Dictionary<MessageType, IMessageHandler> _messageHandlers =
        new Dictionary<MessageType, IMessageHandler>();

    private int _clientId = 0; // This id should be generated during first handshake

    public void StartServer(int port)
    {
        this.Port = port;
        _connection = new UdpConnection(port, this);
        initialized = true;

        _messageHandlers.Add(MessageType.HandshakeClient, new HandShakeHandler(AddClient));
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
            //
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

    private void OnDestroy()
    {
        _clients.Clear();

        _connection?.Close();
    }

    void RemoveClient(IPEndPoint ip)
    {
        if (_ipToId.ContainsKey(ip))
        {
            Debug.Log("Removing client: " + ip.Address);
            _clients.Remove(_ipToId[ip]);
        }

        initialized = false;
    }

    public void OnReceiveData(byte[] data, IPEndPoint ip)
    {
        HandleReceivedData(data, ip);

        if (OnReceiveEvent != null)
            OnReceiveEvent.Invoke(data, ip);
    }

    private void HandleReceivedData(byte[] data, IPEndPoint ip)
    {
        IMessage message = PackageHandler.ParsePackage(data);

        message.LogData();

        _messageHandlers[message.GetMessageType()].Handle(message, ip);
    }

    // public void HandleReceivedData(byte[] data, IPEndPoint ip)
    // {
    //     List<byte> readData = new List<byte>();
    //     List<float> inputs = new List<float>();
    //     for (int i = 0; i < data.Length; i++)
    //     {
    //         readData.Add(data[i]);
    //
    //         if (readData.Count == 4)
    //         {
    //             inputs.Add(BitConverter.ToSingle(readData.ToArray()));
    //             readData.Clear();
    //         }
    //     }
    //
    //     if (inputs.Count > 0)
    //     {
    //         //Handle movement input
    //         Debug.Log(inputs[0]);
    //         Debug.Log(inputs[1]);
    //
    //         int id = _ipToId[ip];
    //
    //         _idToObj[id].transform.position += new Vector3(inputs[0], 0, inputs[1]);
    //
    //         List<byte> casdata = new List<byte>(data);
    //         byte[] idToAdd = BitConverter.GetBytes(id);
    //         casdata.AddRange(idToAdd);
    //         Broadcast(casdata.ToArray());
    //     }
    // }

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
            _connection.FlushReceiveData();
    }
}