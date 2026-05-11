using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Network;
using Network.BaseDLL;
using Network.Packets;
using System.Collections.Generic;
using System.Net;
using ianco99.ToolBox.DataFlow;

public partial class ServerManager : IService, ITickable
{
	public bool IsPersistance => true;

	NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
	NetworkRandomRegistry NetworkRandomRegistry => ServiceProvider.Instance.GetService<NetworkRandomRegistry>();
	
	private Dictionary<int, Client> _clients = new Dictionary<int, Client>();
	public readonly Dictionary<IPEndPoint, int> _ipToId = new Dictionary<IPEndPoint, int>();

	public Dictionary<int, Client> Clients => _clients;
	
	private int _currentClientId = 0; // This id should be generated during first handshake
	
	public void AddClient(string clientName, IPEndPoint ip)
	{
		if (!_ipToId.ContainsKey(ip))
		{
			NetBananaConsole.Error("Adding client: " + clientName);

			int id = _currentClientId;
			_ipToId.Add(ip, _currentClientId);

			Client newCLient = new Client(ip, id, 0f, clientName);
			_clients.Add(_currentClientId, newCLient);

			_currentClientId++;

			NetworkService.Connections.Add(-1, new Client(-1, "Server"));
			NetworkService.Connections.Add(id, newCLient);
			NetworkService.AcknowledgeHandshake(ip, id);

			// Pass 'true' for isServer
			NetworkRandomRegistry.SetSeed(NetworkService.RandSeed, -1, true);
			NetworkRandomRegistry.SetSeed(NetworkService.RandSeed, id, true);
			

			NetBananaConsole.Log($"CLIENT LIST:");

			foreach (Client client in _clients.Values)
			{
                NetBananaConsole.Log($"{client.id} , {client.name}");
			}
		}
	}

	public void Tick(float deltaTime)
	{
		List<int> clientsToRemove = new List<int>();

		foreach (var client in _clients.Values)
		{
			client.lastPingElapsed += deltaTime;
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
			}
		}
	}
}
