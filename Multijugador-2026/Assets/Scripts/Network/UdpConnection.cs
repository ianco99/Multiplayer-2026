using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

public class UdpConnection
{
    private struct DataReceived
    {
        public byte[] data;
        public IPEndPoint ipEndPoint;
    }

    private readonly UdpClient connection;
    private IReceiveData receiver = null;
    private Queue<DataReceived> dataReceivedQueue = new Queue<DataReceived>();

    object handler = new object();
    
    public UdpConnection(int port, IReceiveData receiver = null)
    {
        connection = new UdpClient(port);

        this.receiver = receiver;

        connection.BeginReceive(OnReceive, null);
    }

    public UdpConnection(IPAddress ip, int port, IReceiveData receiver = null)
    {
        connection = new UdpClient();
        connection.Connect(ip, port);

        this.receiver = receiver;

        connection.BeginReceive(OnReceive, null);
    }

    public void Close()
    {
        connection.Close();
    }

    public void FlushReceiveData()
    {
        lock (handler)
        {
            while (dataReceivedQueue.Count > 0)
            {
                DataReceived dataReceived = dataReceivedQueue.Dequeue();
                if (receiver != null)
                    receiver.OnReceiveData(dataReceived.data, dataReceived.ipEndPoint);
            }
        }
    }

    void OnReceive(IAsyncResult ar)
    {
        try
        {
            // 1. End the receive operation first
            IPEndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
            byte[] buffer = connection.EndReceive(ar, ref remoteEP);

            if (buffer != null && buffer.Length > 0)
            {
                DataReceived item = new DataReceived { data = buffer, ipEndPoint = remoteEP };
            
                lock (handler)
                {
                    dataReceivedQueue.Enqueue(item);
                }
            }
        
            // 2. Only restart if the connection is still valid
            if (connection != null) 
            {
                connection.BeginReceive(OnReceive, null);
            }
        }
        catch (ObjectDisposedException)
        {
            // Normal behavior when the socket is closed intentionally
        }
        catch (SocketException e)
        {
            UnityEngine.Debug.LogError($"[UdpConnection] Socket Error: {e.Message}");
            // Decide here if you want to stop listening or retry
        }
    }

    public void Send(byte[] data)
    {
        connection.Send(data, data.Length);
    }

    public void Send(byte[] data, IPEndPoint ipEndpoint)
    {
        connection.Send(data, data.Length, ipEndpoint);
    }
}