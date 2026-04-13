using System;
using System.Collections.Generic;
using System.Net;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network;
using Network.BaseDLL;
using Network.Messages;
using Network.Packets;
using UnityEngine;

internal class ServerManager : IService, IReceiveData
{
	public bool IsPersistance => true;
	EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
	PacketFactory PacketFactory => ServiceProvider.Instance.GetService<PacketFactory>();
	NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();


	[SerializeField] private GameObject playerObject;

	public IPAddress IPAddress { get; private set; }

	public int Port { get; private set; }

	public bool initialized = false;

	public int timeOut = 30;

	public Action<byte[], IPEndPoint> OnReceiveEvent;

	//TODO: Last ping for each client
	public DateTime lastPing;

	private UdpConnection _connection;





	

	

	private void NotifyClients(int id, string clientName)
	{
		NetAddClient addClient = new NetAddClient(id, clientName);
		//Broadcast(addClient);
	}


	public void OnReceiveData(byte[] data, IPEndPoint ip)
	{
		HandleReceivedData(data, ip);

		if (OnReceiveEvent != null)
			OnReceiveEvent.Invoke(data, ip);
	}

	private void HandleReceivedData(byte[] data, IPEndPoint ip)
	{
		NetworkPacket netPacket = NetworkPacket.DeserializePacket(data);
		// if (_ipToId.ContainsKey(ip))
		// {
		// 	PacketHandler.HandlePacket(netPacket);
		// }
		// else
		// {
		// 	PacketHandler.HandleFirstPacket(netPacket, ip);
		// }
	}


	private void OnDestroy()
	{
		
	}
}