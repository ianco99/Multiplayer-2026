using System;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using UnityEngine;

namespace Gameplay
{
	internal sealed class NetworkStartup : MonoBehaviour
	{
		NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
		ServerManager ServerManager => ServiceProvider.Instance.GetService<ServerManager>();
        ClientManager ClientManager => ServiceProvider.Instance.GetService<ClientManager>();
		private NetworkConsole sdadas;
		
		[SerializeField] private bool IsServer;
		private void Start()
		{
			ServiceProvider.Instance.AddService<NetworkService>(new NetworkService());
			
			NetworkService.Init();
			
			NetworkService.LateInit();
			
			sdadas = new NetworkConsole();
			
			if(IsServer)
				NetworkService.StartServer(5005);
		}

		private void Update()
		{
			NetworkService.Tick(Time.deltaTime);

			if()
			if (Input.GetKeyDown(KeyCode.Alpha1))
				NetworkService.SimplePacket();
			if (Input.GetKeyDown(KeyCode.Alpha2))
				NetworkService.SortablePacket();
			if (Input.GetKeyDown(KeyCode.Alpha3))
				NetworkService.ImportantPacket();
			if (Input.GetKeyDown(KeyCode.Alpha4))
				NetworkService.ImportantSortablePacket();
			if (Input.GetKeyDown(KeyCode.Alpha5))
				NetworkService.CriticalPacket();
			if (Input.GetKeyDown(KeyCode.Alpha6))
				NetworkService.CriticalEncryptedPacket();
		}

		private void OnDestroy()
		{
			NetworkService.Dispose();
		}
	}
}