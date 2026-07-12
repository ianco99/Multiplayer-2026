using ianco99.ToolBox.Events;

namespace Game
{
	public struct CastleDestroyedEvent : IEvent
	{
		public int ownerClientId;
		public void Assign(params object[] parameters)
		{
			ownerClientId = (int)parameters[0];
		}

		public void Reset()
		{
			ownerClientId = 0;
		}
	}
}