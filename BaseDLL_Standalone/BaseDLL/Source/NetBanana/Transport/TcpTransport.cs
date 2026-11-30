using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace NetBanana.Transport
{
    [Transport(TransportKind.Tcp)]
    public sealed class TcpTransport : ITransport
    {
        private const int SERVER_CONNECTION_ID = 0;
        private const int FRAME_LENGTH_SIZE = sizeof(int);
        private const int MAX_FRAME_SIZE = 16 * 1024 * 1024;
        private const int THREAD_JOIN_MILLISECONDS = 500;

        private readonly ConcurrentQueue<TransportEvent> incomingEvents;
        private readonly Dictionary<int, TcpClient> clientByConnectionID;
        private readonly object connectionsLock;

        private TcpListener listener;
        private Thread acceptThread;
        private TcpClient connectingClient;
        private volatile bool isRunning;
        private int nextConnectionID;

        public TransportKind Kind => TransportKind.Tcp;
        public bool RequiresIntegrityCheck => false;

        public TcpTransport()
        {
            incomingEvents = new ConcurrentQueue<TransportEvent>();
            clientByConnectionID = new Dictionary<int, TcpClient>();
            connectionsLock = new object();
        }

        public void StartServer(int port)
        {
            isRunning = true;
            nextConnectionID = SERVER_CONNECTION_ID + 1;
            listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            acceptThread = new Thread(AcceptLoop);
            acceptThread.IsBackground = true;
            acceptThread.Start();
        }

        public void Connect(string address, int port)
        {
            isRunning = true;
            TcpClient client = new TcpClient();
            client.NoDelay = true;
            connectingClient = client;

            Thread connectThread = new Thread(() => ConnectLoop(client, address, port));
            connectThread.IsBackground = true;
            connectThread.Start();
        }

        public void Send(int connectionID, byte[] data)
        {
            TcpClient client;

            lock (connectionsLock)
            {
                if (!clientByConnectionID.TryGetValue(connectionID, out client))
                    return;
            }

            byte[] frame = new byte[FRAME_LENGTH_SIZE + data.Length];
            frame[0] = (byte)data.Length;
            frame[1] = (byte)(data.Length >> 8);
            frame[2] = (byte)(data.Length >> 16);
            frame[3] = (byte)(data.Length >> 24);
            Buffer.BlockCopy(data, 0, frame, FRAME_LENGTH_SIZE, data.Length);

            try
            {
                lock (client)
                {
                    client.GetStream().Write(frame, 0, frame.Length);
                }
            }
            catch (IOException)
            {
                Disconnect(connectionID);
            }
            catch (InvalidOperationException)
            {
                Disconnect(connectionID);
            }
        }

        public void Disconnect(int connectionID)
        {
            TcpClient client;

            lock (connectionsLock)
            {
                if (!clientByConnectionID.TryGetValue(connectionID, out client))
                    return;

                clientByConnectionID.Remove(connectionID);
            }

            client.Close();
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
            List<TcpClient> clients;

            lock (connectionsLock)
            {
                isRunning = false;
                clients = new List<TcpClient>(clientByConnectionID.Values);
                clientByConnectionID.Clear();

                if (connectingClient != null)
                    clients.Add(connectingClient);

                connectingClient = null;
            }

            if (listener != null)
            {
                listener.Stop();
                listener = null;
            }

            for (int i = 0; i < clients.Count; i++)
            {
                clients[i].Close();
            }

            if (acceptThread != null)
            {
                acceptThread.Join(THREAD_JOIN_MILLISECONDS);
                acceptThread = null;
            }
        }

        private void ConnectLoop(TcpClient client, string address, int port)
        {
            try
            {
                client.Connect(address, port);
            }
            catch (SocketException)
            {
                FailConnect(client);
                return;
            }
            catch (InvalidOperationException)
            {
                FailConnect(client);
                return;
            }

            lock (connectionsLock)
            {
                if (!isRunning)
                {
                    client.Close();
                    return;
                }

                connectingClient = null;
                AddConnection(SERVER_CONNECTION_ID, client);
            }
        }

        private void FailConnect(TcpClient client)
        {
            lock (connectionsLock)
            {
                if (!isRunning)
                    return;

                connectingClient = null;
            }

            client.Close();
            incomingEvents.Enqueue(new TransportEvent(TransportEventKind.Disconnected, SERVER_CONNECTION_ID, null));
        }

        private void AcceptLoop()
        {
            while (isRunning)
            {
                TcpClient client;

                try
                {
                    client = listener.AcceptTcpClient();
                }
                catch (SocketException)
                {
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }

                client.NoDelay = true;
                int connectionID;

                lock (connectionsLock)
                {
                    connectionID = nextConnectionID;
                    nextConnectionID++;
                }

                AddConnection(connectionID, client);
            }
        }

        private void AddConnection(int connectionID, TcpClient client)
        {
            lock (connectionsLock)
            {
                clientByConnectionID.Add(connectionID, client);
            }

            incomingEvents.Enqueue(new TransportEvent(TransportEventKind.Connected, connectionID, null));

            Thread readThread = new Thread(() => ReadLoop(connectionID, client));
            readThread.IsBackground = true;
            readThread.Start();
        }

        private void ReadLoop(int connectionID, TcpClient client)
        {
            byte[] lengthBuffer = new byte[FRAME_LENGTH_SIZE];

            try
            {
                NetworkStream stream = client.GetStream();

                while (isRunning)
                {
                    if (!ReadExactly(stream, lengthBuffer, FRAME_LENGTH_SIZE))
                        break;

                    int frameLength = lengthBuffer[0] | (lengthBuffer[1] << 8) | (lengthBuffer[2] << 16) | (lengthBuffer[3] << 24);

                    if (frameLength < 0 || frameLength > MAX_FRAME_SIZE)
                        break;

                    byte[] frame = new byte[frameLength];

                    if (!ReadExactly(stream, frame, frameLength))
                        break;

                    incomingEvents.Enqueue(new TransportEvent(TransportEventKind.Data, connectionID, frame));
                }
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }

            Disconnect(connectionID);
        }

        private static bool ReadExactly(NetworkStream stream, byte[] buffer, int count)
        {
            int offset = 0;

            while (offset < count)
            {
                int read = stream.Read(buffer, offset, count - offset);

                if (read <= 0)
                    return false;

                offset += read;
            }

            return true;
        }
    }
}
