using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using Network;
using Network.BaseDLL;
using Network.Events;
using Network.interfaces;
using Network.Messages;
using Network.Messages.Handlers;
using Network.Packets;
using UnityEngine;

internal class ServerManager : NetworkService, IReceiveData
{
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

	public Dictionary<int, Client> _clients = new Dictionary<int, Client>();
	public readonly Dictionary<IPEndPoint, int> _ipToId = new Dictionary<IPEndPoint, int>();
	private readonly Dictionary<int, GameObject> _idToObj = new Dictionary<int, GameObject>();


	private int _clientId = 0; // This id should be generated during first handshake

	public void StartServer(int port)
	{
		this.Port = port;
	}

	public void AddClient(string clientName, IPEndPoint ip)
	{
		if (!_ipToId.ContainsKey(ip))
		{
			Debug.Log("Adding client: " + clientName);

			int id = _clientId;
			_ipToId[ip] = _clientId;

			_clients.Add(_clientId, new Client(ip, id, Time.realtimeSinceStartup, clientName));

			_clientId++;

			//AcknowledgeHandshake(ip, id);

			//GameObject go = Instantiate(playerObject, null);
			//go.transform.position = Vector3.zero;
			//_idToObj.Add(id, go);

			Debug.Log($"CLIENT LIST:");

			foreach (Client client in _clients.Values)
			{
				Debug.Log($"{client.id} , {client.name}");
			}
		}
	}

	public void RemoveClient(IPEndPoint ip, bool voluntarily = true)
	{
		if (_ipToId.ContainsKey(ip))
		{
			int id = _ipToId[ip];
			_ipToId.Remove(ip);
			_clients.Remove(id);

			//var gameObject = _idToObj[id];

			//Destroy(gameObject);

			_idToObj.Remove(id);

			Debug.LogWarning($"REMOVED CLIENT BY DISCONNECTION. WAS IT VOLUNTARILY? {voluntarily}");
		}
	}

	private void AcknowledgeHandshake(IPEndPoint ip, int id)
	{
		NetworkPacket packet = PacketFactory.BuildHandshakeServer(_clients, id);
	}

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
		if (_ipToId.ContainsKey(ip))
		{
			PacketHandler.HandlePacket(data);
		}
		else
		{
			PacketHandler.HandleFirstPacket(data, ip);
		}
	}


	private void OnDestroy()
	{
		_clients.Clear();

		_connection?.Close();

		initialized = false;
	}
}