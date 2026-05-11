using System;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.BaseDLL.Object;
using Network.BaseDLL.Object.Events;

namespace Network.Factory
{
	internal sealed class NetworkObjectFactory : IService, IDisposable
	{
		public bool IsPersistance => true;

		private NetworkObjectRegistry NetworkObjectRegistry =>
			ServiceProvider.Instance.GetService<NetworkObjectRegistry>();
		
		private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

		private NetworkObject baseObject;
		private uint lastAssignedObjectId;

		public NetworkObjectFactory(NetworkObject baseObject)
		{
			lastAssignedObjectId = NetworkObject.UNASSIGNED_OBJECT_ID;
			this.baseObject = baseObject;
		}

		public void CreateObject()
		{
			NetworkObject go = new NetworkObject();
			
			go.name = $"Network: {go.ID}";
			
			NetworkObjectRegistry.Register(go);
			
			EventBus.Raise<NetworkObjectCreatedEvent>(go);
		}
		
		
		public void Dispose()
		{
			
		}
	}
}