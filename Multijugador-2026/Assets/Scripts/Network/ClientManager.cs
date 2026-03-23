using System;
using System.Collections.Generic;
using System.Net;
using UnityEngine;

namespace Network
{
    public class ClientManager : MonoBehaviourSingleton<ClientManager>, IReceiveData
    {
        [SerializeField] private GameObject playerObject;
        public bool initialized = false;
        public Action<byte[], IPEndPoint> OnReceiveEvent;
        private const string ElseConnectionMessageData = "Client connection";
        private const string OwnConnectionMessageData = "Your connection";
        private readonly byte[] _connectionMessage = System.Text.Encoding.UTF8.GetBytes("Client connection");
        private readonly Dictionary<int, GameObject> _idToObj = new Dictionary<int, GameObject>();

        private int MyID = -1;
        public IPAddress IPAddress
        {
            get; private set;
        }

        public int port
        {
            get; private set;
        }
        
        private UdpConnection _connection;

        public void OnReceiveData(byte[] data, IPEndPoint ipEndpoint)
        {
            List<byte> copyData = new List<byte>(data);
            List<byte> idData = new List<byte>();
            
            for (int i = 0; i < 4; i++)
            {
                idData.Add(copyData[^1]);
                copyData.RemoveAt(copyData.Count - 1);
            }
            
            int id = BitConverter.ToInt32(idData.ToArray(), 0);
            
            string message = System.Text.ASCIIEncoding.UTF8.GetString(copyData.ToArray());
            Debug.Log("original data: " + data.Length);
            Debug.Log("Id data: " + idData.Count);
            Debug.Log("Trimmed data: " + copyData.Count);
            
            Debug.Log(message);
            if (message == ElseConnectionMessageData)
            {
                if (id == MyID)
                    return;
                
                GameObject instantiated = Instantiate(playerObject, null);
                instantiated.transform.position = Vector3.zero;
                
                _idToObj.Add(id, instantiated);
            }
            else if (message == OwnConnectionMessageData)
            {
                MyID = id;
                GameObject instantiated = Instantiate(playerObject, null);
                instantiated.transform.position = Vector3.zero;
                InputListener.Instance.player = instantiated;
                
                _idToObj.Add(id, instantiated);
            }
            else
            {
                HandleReceivedData(copyData.ToArray(), id);
            }
            
            if (OnReceiveEvent != null)
                OnReceiveEvent.Invoke(data, ipEndpoint);
        }

        private void OnDestroy()
        {
            _connection?.Close();
        }

        public void HandleReceivedData(byte[] data, int id)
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
                _idToObj[id].transform.position += new Vector3(inputs[0], 0, inputs[1]);
            }
        }
        
        public void StartClient(IPAddress ip, int port)
        {
            this.port = port;
            this.IPAddress = ip;

            _connection = new UdpConnection(ip, port, this);
            initialized = true;
        }
        
        public void SendToServer(byte[] data)
        {
            _connection.Send(data);
        }

        public void SendFirstToServer(string clientName)
        {
            NetHandShake handshake = new NetHandShake(clientName);
            _connection.Send(handshake.Serialize());
        }
        
        void Update()
        {
            // Flush the data in main thread
            if (_connection != null)
                _connection.FlushReceiveData();
        }
    }
}