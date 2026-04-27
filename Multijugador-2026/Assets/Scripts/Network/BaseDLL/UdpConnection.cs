using NetBanana.Logs;
using System;
using System.Collections.Concurrent;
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

	internal readonly UdpClient connection;
	private IReceiveData receiver = null;
	private ConcurrentQueue<DataReceived> dataReceivedQueue = new ConcurrentQueue<DataReceived>();

	bool initialized = false;
	
	object handler = new object();

	public UdpConnection(int port, IReceiveData receiver = null)
	{
		connection = new UdpClient(port);

		this.receiver = receiver;

		connection.BeginReceive(OnReceive, null);
		
		initialized = true;
	}

	public UdpConnection(IPAddress ip, int port, IReceiveData receiver = null)
	{
		connection = new UdpClient();
		connection.Connect(ip, port);

		this.receiver = receiver;

		connection.BeginReceive(OnReceive, null);

		initialized = true;
	}

	public void Close()
	{
		connection.Close();

		initialized = false;
	}

	public void FlushReceiveData()
	{
		lock (handler)
		{
			while (dataReceivedQueue.Count > 0)
			{
				dataReceivedQueue.TryDequeue(out DataReceived dataReceived);

				if (receiver != null)
				{
					receiver.OnReceiveData(dataReceived.data, dataReceived.ipEndPoint);
				}
			}
		}
	}

	void OnReceive(IAsyncResult ar)
	{
		if (!initialized)
			return;
		
		try
		{
			DataReceived dataReceived = new DataReceived();
			dataReceived.data = connection.EndReceive(ar, ref dataReceived.ipEndPoint);

			lock (handler)
			{
				dataReceivedQueue.Enqueue(dataReceived);
			}
		}
		catch (SocketException e)
		{
            // This happens when a client disconnects, as we fail to send to that port.
            NetBananaConsole.Error("[UdpConnection] " + e.Message);
		}

		connection.BeginReceive(OnReceive, null);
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