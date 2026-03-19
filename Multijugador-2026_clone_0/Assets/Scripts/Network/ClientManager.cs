using System;
using System.Net;

namespace Network
{
    public class ClientManager : MonoBehaviourSingleton<ClientManager>, IReceiveData
    {
        public bool Initialized = false;
        public Action<byte[], IPEndPoint> OnReceiveEvent;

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
            if (OnReceiveEvent != null)
                OnReceiveEvent.Invoke(data, ipEndpoint);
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
        
        void Update()
        {
            // Flush the data in main thread
            if (connection != null)
                connection.FlushReceiveData();
        }
    }
}