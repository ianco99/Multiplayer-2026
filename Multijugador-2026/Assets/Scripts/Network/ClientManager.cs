using System;
using System.Collections.Generic;
using System.Net;
using UnityEngine;

namespace Network
{
    public class ClientManager : MonoBehaviourSingleton<ClientManager>, IReceiveData
    {
        [SerializeField] private GameObject playerObject;
        public bool Initialized = false;
        public Action<byte[], IPEndPoint> OnReceiveEvent;
        private const string connectionMessageData = "Client connection";
        private byte[] connectionMessage = System.Text.ASCIIEncoding.UTF8.GetBytes("Client connection");
        public IPAddress ipAddress
        {
            get; private set;
        }

        public int port
        {
            get; private set;
        }
        
        private UdpConnection connection;

        public void OnReceiveData(byte[] data, IPEndPoint ipEndpoint)
        {
            string message = System.Text.ASCIIEncoding.UTF8.GetString(data);
        
            if (message == connectionMessageData)
            {
                GameObject instantiated = Instantiate(playerObject, null);
                instantiated.transform.position = Vector3.zero;
                InputListener.Instance.player = instantiated;
            }
            else
            {
                HandleReceivedData(data);
            }
            
            if (OnReceiveEvent != null)
                OnReceiveEvent.Invoke(data, ipEndpoint);
        }
        
        public void HandleReceivedData(byte[] data)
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
                playerObject.transform.position += new Vector3(inputs[0], 0, inputs[1]);
            }
        }
        
        public void StartClient(IPAddress ip, int port)
        {
            this.port = port;
            this.ipAddress = ip;

            connection = new UdpConnection(ip, port, this);
            Initialized = true;
        }
        
        public void SendToServer(byte[] data)
        {
            connection.Send(data);
        }

        public void SendFirstToServer()
        {
            connection.Send(connectionMessage);
        }
        
        void Update()
        {
            // Flush the data in main thread
            if (connection != null)
                connection.FlushReceiveData();
        }
    }
}