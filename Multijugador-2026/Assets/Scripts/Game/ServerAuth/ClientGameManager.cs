using System;
using Gameplay;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
using NetBanana.Messages;
using NetBanana.Messages.ArchitecturalTypes;
using UnityEngine;

namespace Game.ServerAuth
{
	public class ClientGameManager : MonoBehaviour
	{
		[SerializeField] private ServerGameManager serverGameManager;
		private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
		private void Awake()
		{
			if (GameSession.bootstrappedSession)
				return;
			
			EventBus.Subscribe<ProcessPacketEvent<NetGameStart>>(SetupGame);
			EventBus.Subscribe<ProcessPacketEvent<NetSpawnApproval>>(HandleSpawnEvent);
		}

		private void HandleSpawnEvent(in ProcessPacketEvent<NetSpawnApproval> callback)
		{
			UnityEngine.Vector3 data = new UnityEngine.Vector3(callback.message.Position.X, callback.message.Position.Y,
				callback.message.Position.Z);

			UnityEngine.Quaternion rotatt = new UnityEngine.Quaternion(callback.message.Rotation.X,
				callback.message.Rotation.Y,
				callback.message.Rotation.Z, callback.message.Rotation.W);
		
			for (int i = 0; i < serverGameManager.instantiableObjects.Length; i++)
			{
				if (serverGameManager.instantiableObjects[i].typeId == callback.message.TypeId)
				{
					var daata = Instantiate(serverGameManager.instantiableObjects[i].prefab, data, rotatt);

					daata.GetComponent<NetworkBehaviour>()
						.Setup(callback.message.OwnerClientId, callback.message.EntityInstanceId);

					if (callback.message.TypeId == 2 || callback.message.TypeId == 3)
					{
						ServerUnitModel unit = daata.GetComponent<ServerUnitModel>();
						unit.SetUpNetwork(callback.message.OwnerClientId, callback.message.TypeId);
					}
					else if (callback.message.TypeId == 0 || callback.message.TypeId == 1)
					{
						ServerCastleModel castle = daata.GetComponent<ServerCastleModel>();
						castle.SetUpNetwork(callback.message.OwnerClientId, callback.message.TypeId);
					}
				}
			}
		}

		private void SetupGame(in ProcessPacketEvent<NetGameStart> callback)
		{
			serverGameManager.SetUpNetwork();

		}
	}
}