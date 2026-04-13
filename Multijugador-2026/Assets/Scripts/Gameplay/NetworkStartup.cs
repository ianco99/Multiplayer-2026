using System;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using UnityEngine;

namespace Gameplay
{
	internal sealed class NetworkStartup : MonoBehaviour
	{
		NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
		private void Start()
		{
			ServiceProvider.Instance.AddService<NetworkService>(new NetworkService());
			
			NetworkService.Init();
			
			NetworkService.LateInit();
		}

		private void Update()
		{
			NetworkService.Tick(Time.deltaTime);
		}

		private void OnDestroy()
		{
			NetworkService.Dispose();
		}
	}
}