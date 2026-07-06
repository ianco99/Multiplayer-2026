using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana;
using NetBanana.BaseDLL;
using System.Collections.Generic;
using System.Net;
using ianco99.ToolBox.DataFlow;
using NetBanana.Security;

public partial class ServerManager : IService, ITickable
{
	public bool IsPersistance => true;

	NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
	NetworkRandomRegistry NetworkRandomRegistry => ServiceProvider.Instance.GetService<NetworkRandomRegistry>();
	
	private Dictionary<int, Client> _clients = new Dictionary<int, Client>();
	public readonly Dictionary<IPEndPoint, int> _ipToId = new Dictionary<IPEndPoint, int>();

	public Dictionary<int, Client> Clients => _clients;

	private int _currentClientId = 0;

	public void AddClient(string clientName, IPEndPoint ip)
	{
		if (!_ipToId.ContainsKey(ip))
		{
			int id = _currentClientId++;

			_ipToId.Add(ip, id);
			Client newClient = new Client(ip, id, 0f, clientName);
			_clients[id] = newClient;
			NetworkService.Connections.Add(id, newClient);
			NetworkService.AcknowledgeHandshake(ip, id);
			NetworkRandomRegistry.SetSeed(NetworkService.RandSeed, id, true);
			NetBananaConsole.Error($"Added client {clientName} id={id}");
		}
	}

	public void Tick(float deltaTime)
	{
		List<int> clientsToRemove = new List<int>();

		foreach (var client in _clients.Values)
		{
			client.lastActivityElapsed += deltaTime;

			// PDF Requirement: Disconnect if no ping for > 5s
			if (client.lastPingElapsed > 5f)
			{
				NetBananaConsole.Error($"Server: Client {client.name} (ID: {client.id}) timed out (no ping for 5s)");
				clientsToRemove.Add(client.id);
			}
			// PDF Requirement: Disconnect if AFK for > 30s
			else if (client.lastActivityElapsed > 30f)
			{
				NetBananaConsole.Error($"Server: Client {client.name} (ID: {client.id}) is AFK (no activity for 30s)");
				clientsToRemove.Add(client.id);
			}
		}

		foreach (int id in clientsToRemove)
		{
			if (_clients.ContainsKey(id))
			{
				NetworkService.RemoveClient(_clients[id].ipEndPoint, false);
				_clients.Remove(id);

				NetworkService.BroadcastDisconnectTimeout(id);

				if (_clients.Count == 1)
				{
					foreach (KeyValuePair<int, Client> remaining in _clients)
					{
						NetworkService.BroadcastMatchWinner(remaining.Key);
						break;
					}
				}
			}
		}
	}
}
