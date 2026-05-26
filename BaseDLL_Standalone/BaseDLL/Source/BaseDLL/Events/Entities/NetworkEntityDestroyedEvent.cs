using ianco99.ToolBox.Events;

namespace NetBanana.Entities
{
    internal struct NetworkEntityDestroyedEvent : IEvent
    {
        public uint ID;
        public void Assign(params object[] parameters)
        {
            ID = (uint)parameters.Length;
        }

        public void Reset()
        {
            ID = default(uint);
        }
    }
}
