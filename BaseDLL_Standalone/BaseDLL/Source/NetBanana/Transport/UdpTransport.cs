using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace NetBanana.Transport
{
    [Transport(TransportKind.Udp)]
    internal sealed class UdpTransport : ITransport
    {
        private const int SIO_UDP_CONNRESET = -1744830452;
        private const int SERVER_CONNECTION_ID = 0;
        private const int RECEIVE_BUFFER_SIZE = 65536;
        private const int THREAD_JOIN_MILLISECONDS = 500;

        private readonly ConcurrentQueue<TransportEvent> incomingEvents;
        private readonly Dictionary<IPEndPoint, int> connectionIDByEndPoint;
        private readonly Dictionary<int, IPEndPoint> endPointByConnectionID;
        private readonly object connectionsLock;

        private Socket socket;
        private Thread receiveThread;
        private volatile bool isRunning;
        private bool isServer;
        private int nextConnectionID;

        public TransportKind Kind => TransportKind.Udp;
        public bool RequiresIntegrityCheck => true;

        public UdpTransport()
        {
            incomingEvents = new ConcurrentQueue<TransportEvent>();
            connectionIDByEndPoint = new Dictionary<IPEndPoint, int>();
            endPointByConnectionID = new Dictionary<int, IPEndPoint>();
            connectionsLock = new object();
        }

        public void StartServer(int port)
        {
            isServer = true;
            nextConnectionID = SERVER_CONNECTION_ID + 1;
            CreateSocket(new IPEndPoint(IPAddress.Any, port));
            StartReceiving();
        }

        public void Connect(string address, int port)
        {
            isServer = false;
            CreateSocket(new IPEndPoint(IPAddress.Any, 0));

            IPEndPoint serverEndPoint = new IPEndPoint(ResolveAddress(address), port);

            lock (connectionsLock)
            {
                connectionIDByEndPoint.Add(serverEndPoint, SERVER_CONNECTION_ID);
                endPointByConnectionID.Add(SERVER_CONNECTION_ID, serverEndPoint);
            }

            incomingEvents.Enqueue(new TransportEvent(TransportEventKind.Connected, SERVER_CONNECTION_ID, null));
            StartReceiving();
        }

        public void Send(int connectionID, byte[] data)
        {
            IPEndPoint endPoint;

            lock (connectionsLock)
            {
                if (!endPointByConnectionID.TryGetValue(connectionID, out endPoint))
                    return;
            }

            if (socket != null)
                socket.SendTo(data, endPoint);
        }

        public void Disconnect(int connectionID)
        {
            bool wasConnected;

            lock (connectionsLock)
            {
                wasConnected = endPointByConnectionID.TryGetValue(connectionID, out IPEndPoint endPoint);

                if (wasConnected)
                {
                    endPointByConnectionID.Remove(connectionID);
                    connectionIDByEndPoint.Remove(endPoint);
                }
            }

            if (wasConnected)
                incomingEvents.Enqueue(new TransportEvent(TransportEventKind.Disconnected, connectionID, null));
        }

        public void Poll(List<TransportEvent> receivedEvents)
        {
            while (incomingEvents.TryDequeue(out TransportEvent transportEvent))
            {
                receivedEvents.Add(transportEvent);
            }
        }

        public void Close()
        {
            isRunning = false;

            if (socket != null)
            {
                socket.Close();
                socket = null;
            }

            if (receiveThread != null)
            {
                receiveThread.Join(THREAD_JOIN_MILLISECONDS);
                receiveThread = null;
            }
        }

        private void CreateSocket(IPEndPoint localEndPoint)
        {
            socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);

            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                socket.IOControl((IOControlCode)SIO_UDP_CONNRESET, new byte[] { 0, 0, 0, 0 }, null);

            socket.Bind(localEndPoint);
        }

        private void StartReceiving()
        {
            isRunning = true;
            receiveThread = new Thread(ReceiveLoop);
            receiveThread.IsBackground = true;
            receiveThread.Start();
        }

        private void ReceiveLoop()
        {
            byte[] buffer = new byte[RECEIVE_BUFFER_SIZE];

            while (isRunning)
            {
                EndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);
                int receivedBytes;

                try
                {
                    receivedBytes = socket.ReceiveFrom(buffer, ref remoteEndPoint);
                }
                catch (SocketException)
                {
                    if (!isRunning)
                        return;

                    continue;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }

                byte[] data = new byte[receivedBytes];
                Buffer.BlockCopy(buffer, 0, data, 0, receivedBytes);
                EnqueueData((IPEndPoint)remoteEndPoint, data);
            }
        }

        private void EnqueueData(IPEndPoint remoteEndPoint, byte[] data)
        {
            int connectionID;
            bool isNewConnection = false;

            lock (connectionsLock)
            {
                if (!connectionIDByEndPoint.TryGetValue(remoteEndPoint, out connectionID))
                {
                    if (!isServer)
                        return;

                    connectionID = nextConnectionID;
                    nextConnectionID++;
                    connectionIDByEndPoint.Add(remoteEndPoint, connectionID);
                    endPointByConnectionID.Add(connectionID, remoteEndPoint);
                    isNewConnection = true;
                }
            }

            if (isNewConnection)
                incomingEvents.Enqueue(new TransportEvent(TransportEventKind.Connected, connectionID, null));

            incomingEvents.Enqueue(new TransportEvent(TransportEventKind.Data, connectionID, data));
        }

        private static IPAddress ResolveAddress(string address)
        {
            if (IPAddress.TryParse(address, out IPAddress parsedAddress))
                return parsedAddress;

            IPAddress[] addresses = Dns.GetHostAddresses(address);

            for (int i = 0; i < addresses.Length; i++)
            {
                if (addresses[i].AddressFamily == AddressFamily.InterNetwork)
                    return addresses[i];
            }

            throw new ArgumentException($"Cannot resolve an IPv4 address for {address}");
        }
    }
}
