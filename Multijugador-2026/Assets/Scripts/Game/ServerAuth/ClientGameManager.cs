using System;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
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
			EventBus.Subscribe<ProcessPacketEvent<NetGameStart>>(SetupGame);
		}

		private void SetupGame(in ProcessPacketEvent<NetGameStart> callback)
		{
			serverGameManager.SetUpNetwork();

			
		}
	}
}