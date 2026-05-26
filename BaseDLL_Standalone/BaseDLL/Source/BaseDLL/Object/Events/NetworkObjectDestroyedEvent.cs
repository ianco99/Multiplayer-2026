using ianco99.ToolBox.Events;

namespace NetBanana.BaseDLL.Object.Events
{
	public struct NetworkObjectDestroyedEvent : IEvent
	{
		public uint ID;

		public void Assign(params object[] parameters)
		{
			ID = (uint)parameters[0];
		}

		public void Reset()
		{
			ID = 0;
		}
	}
}