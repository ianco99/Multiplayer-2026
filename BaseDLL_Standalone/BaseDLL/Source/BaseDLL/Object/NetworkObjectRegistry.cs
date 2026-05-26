using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL.Object.Events;

namespace NetBanana.BaseDLL.Object
{
	public sealed class NetworkObjectRegistry : IService
	{
		public bool IsPersistance => true;

		EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
		
		private Dictionary<uint, NetworkObject> networkObjects;

		public NetworkObjectRegistry()
		{
			networkObjects = new Dictionary<uint, NetworkObject>();
		}

		public NetworkObject this[uint ID] => networkObjects[ID];

		public void Register(NetworkObject networkObject)
		{
			networkObjects.Add(networkObject.ID, networkObject);
		}

		public void Unregister(NetworkObject networkObject)
		{
			if (networkObjects.ContainsKey(networkObject.ID))
			{
				networkObjects.Remove(networkObject.ID);
				EventBus.Raise<NetworkObjectDestroyedEvent>(networkObject.ID);
			}
		}
	}
}