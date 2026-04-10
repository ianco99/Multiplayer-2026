using System;
using ianco99.ToolBox.Services;
using UnityEngine;

namespace Network.BaseDLL.Object
{
	public class NetworkObject : MonoBehaviour
	{
		private NetworkObjectRegistry NetworkObjectRegistry =>
			ServiceProvider.Instance.GetService<NetworkObjectRegistry>();
		
		public static uint UNASSIGNED_OBJECT_ID = 0;
		public uint ID;

		private void OnDestroy()
		{
			NetworkObjectRegistry.Unregister(this);
		}
	}
}