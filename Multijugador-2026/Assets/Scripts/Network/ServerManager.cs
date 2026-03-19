using System;
using System.Collections.Generic;
using System.Net;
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
    private const string connectionMessageData = "Client connection";
    private byte[] connectionMessage = System.Text.ASCIIEncoding.UTF8.GetBytes(connectionMessageData);

    public IPAddress ipAddress { get; private set; }

    public int port { get; private set; }

    public bool Initialized = false;

    public int TimeOut = 30;

    public Action<byte[], IPEndPoint> OnReceiveEvent;

    private UdpConnection connection;

    private readonly Dictionary<int, Client> clients = new Dictionary<int, Client>();
    private readonly Dictionary<IPEndPoint, int> ipToId = new Dictionary<IPEndPoint, int>();
    private readonly Dictionary<int, GameObject> idToObj = new Dictionary<int, GameObject>();

    int clientId = 0; // This id should be generated during first handshake

    public void StartServer(int port)
    {
        this.port = port;
        connection = new UdpConnection(port, this);
        Initialized = true;
    }

    void AddClient(IPEndPoint ip)
    {
        if (!ipToId.ContainsKey(ip))
        {
            Debug.Log("Adding client: " + ip.Address);

            int id = clientId;
            ipToId[ip] = clientId;

            clients.Add(clientId, new Client(ip, id, Time.realtimeSinceStartup));

            clientId++;
            
            Broadcast(connectionMessage);
            GameObject go = Instantiate(playerObject, null);
            go.transform.position = Vector3.zero;
            idToObj.Add(id, go); 
        }
    }

    void RemoveClient(IPEndPoint ip)
    {
        if (ipToId.ContainsKey(ip))
        {
            Debug.Log("Removing client: " + ip.Address);
            clients.Remove(ipToId[ip]);
        }

        Initialized = false;
    }

    public void OnReceiveData(byte[] data, IPEndPoint ip)
    {
        string message = System.Text.ASCIIEncoding.UTF8.GetString(data);

        if (message == connectionMessageData)
        {
            AddClient(ip);
        }

        else
        {
            HandleReceivedData(data, ip);
        }

        if (OnReceiveEvent != null)
            OnReceiveEvent.Invoke(data, ip);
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

            int id = ipToId[ip];

            idToObj[id].transform.position += new Vector3(inputs[0], 0, inputs[1]);
            
            Broadcast(data);
        }
    }

    public void Broadcast(byte[] data)
    {
        using (var iterator = clients.GetEnumerator())
        {
            while (iterator.MoveNext())
            {
                connection.Send(data, iterator.Current.Value.ipEndPoint);
            }
        }
    }

    void Update()
    {
        // Flush the data in main thread
        if (connection != null)
            connection.FlushReceiveData();
    }
}