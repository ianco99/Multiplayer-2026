using System;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL.Object;
using NetBanana.BaseDLL.Object.Events;

namespace NetBanana.Factory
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
			
			go.name = $"NetBanana: {go.ID}";
			
			NetworkObjectRegistry.Register(go);
			
			EventBus.Raise<NetworkObjectCreatedEvent>(go);
		}
		
		
		public void Dispose()
		{
			
		}
	}
}