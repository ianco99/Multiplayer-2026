using System;
using System.Collections.Generic;
using System.Net;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using UnityEngine;

namespace Network.Messages.Handlers
{
	public class HandShakeAcknowledgeHandler : IMessageHandler
	{
		private Action<int, string> setClientDataMethod;
		private Action<string> setNameMethod;

		ClientManager ClientManager => ServiceProvider.Instance.GetService<ClientManager>();
		NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

		public HandShakeAcknowledgeHandler()
		{
		}

		public void Handle(IMessage message, IPEndPoint ip)
		{
			NetHandshakeAcknowledge acknowledge = (NetHandshakeAcknowledge)message;
			Debug.LogError("Received handshake acknowledge");
			
			foreach (Client client in acknowledge.clients.Values)
			{
				ClientManager.AddClientToList(client.id, client.name);
			}

			NetworkService.Connections.Add(-1, new Client(-1, "Server"));

			//TODO: Change to eventbus
			ClientManager.SetClientData(acknowledge.acknowledgeId, acknowledge.acknowledgeClient.name,
				acknowledge.randSeed);
		}
	}
}