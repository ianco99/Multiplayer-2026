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
		}

		private void Update()
		{
			NetworkService.Tick(Time.deltaTime);
		}
	}
}