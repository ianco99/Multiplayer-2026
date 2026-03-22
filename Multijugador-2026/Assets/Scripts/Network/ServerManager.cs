using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using Network;
using UnityEngine;

public struct Client
{
    public float timeStamp;
    public int id;
    public IPEndPoint ipEndPoint;

    public Client(IPEndPoint ipEndPoint, int id, float timeStamp)
    {
        this.timeStamp = timeStamp;
        this.id = id;
        this.ipEndPoint = ipEndPoint;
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

    private int _clientId = 0; // This id should be generated during first handshake

    public void StartServer(int port)
    {
        this.Port = port;
        _connection = new UdpConnection(port, this);
        initialized = true;
    }

    void AddClient(IPEndPoint ip)
    {
        if (!_ipToId.ContainsKey(ip))
        {
            Debug.Log("Adding client: " + ip.Address);

            int id = _clientId;
            _ipToId[ip] = _clientId;

            _clients.Add(_clientId, new Client(ip, id, Time.realtimeSinceStartup));

            _clientId++;

            List<byte> copyData = new List<byte>(_connectionMessage);
            List<byte> baseData = new List<byte>(_connectionMessage);
            copyData.AddRange(BitConverter.GetBytes(id));

            List<byte> copyOwnData = new List<byte>(_ownConnectionMessage);
            copyOwnData.AddRange(BitConverter.GetBytes(id));

            for (int i = 0; i < _clients.Count; i++)
            {
                if (i != id)
                {
                    Debug.LogError("SPAWN THIS CLIENT: " + i);
                    Debug.LogError("CLIENT ID BYTE SIZE: " + BitConverter.GetBytes(i).Length);
                    Debug.LogError("BASE DATA SIZE BEFORE: " + baseData.Count);
                    
                    baseData.AddRange(BitConverter.GetBytes(i));
                    
                    _connection.Send(baseData.ToArray(), ip);
                    baseData.RemoveRange(baseData.Count - 5, 4);
                    
                    Debug.LogError("BASE DATA SIZE AFTER: " + baseData.Count);
                }
            }

            _connection.Send(copyOwnData.ToArray(), ip);
            Broadcast(copyData.ToArray());
            GameObject go = Instantiate(playerObject, null);
            go.transform.position = Vector3.zero;
            _idToObj.Add(id, go);
        }
    }

    private void OnDestroy()
    {
        _clients.Clear();
        
        _connection.Close();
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
        string message = System.Text.ASCIIEncoding.UTF8.GetString(data);
        
        MessageType messageType = PackageHandler.HandlePackage(data);
        Debug.Log(messageType);
        
        if (message == ConnectionMessageData)
        {
            AddClient(ip);
        }

        else
        {
            HandleReceivedData(messageType, data, ip);
        }

        if (OnReceiveEvent != null)
            OnReceiveEvent.Invoke(data, ip);
    }

    private void HandleReceivedData(MessageType messageType, byte[] data, IPEndPoint ip)
    { 
        IMessage message = PackageHandler.ParsePackage(data);
        
        message.LogData();

        switch (message.GetMessageType())
        {
            case MessageType.CorruptedMessage:
                break;
            case MessageType.Handshake_Client:
                AddClient(ip);
                
                break;
            case MessageType.Handshake_Server:
                break;
            case MessageType.ConsoleLog:
                break;
            case MessageType.Ping:
                break;
            case MessageType.Pong:
                break;
            case MessageType.Disconnect:
                break;
            case MessageType.DisconnectTimeout:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    public void HandleReceivedData(byte[] data, IPEndPoint ip)
    {
        List<byte> readData = new List<byte>();
        List<float> inputs = new List<float>();
        for (int i = 0; i < data.Length; i++)
        {
            readData.Add(data[i]);

            if (readData.Count == 4)
            {
                inputs.Add(BitConverter.ToSingle(readData.ToArray()));
                readData.Clear();
            }
        }

        if (inputs.Count > 0)
        {
            //Handle movement input
            Debug.Log(inputs[0]);
            Debug.Log(inputs[1]);

            int id = _ipToId[ip];

            _idToObj[id].transform.position += new Vector3(inputs[0], 0, inputs[1]);

            List<byte> casdata = new List<byte>(data);
            byte[] idToAdd = BitConverter.GetBytes(id);
            casdata.AddRange(idToAdd);
            Broadcast(casdata.ToArray());
        }
    }

    public void Broadcast(byte[] data)
    {
        using (var iterator = _clients.GetEnumerator())
        {
            while (iterator.MoveNext())
            {
                _connection.Send(data, iterator.Current.Value.ipEndPoint);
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