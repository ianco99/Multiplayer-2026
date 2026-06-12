using ianco99.ToolBox.Events;
using NetBanana.Reflection;

namespace BaseDLL.Source.BaseDLL.Entity.Events
{
    public struct DebugRootEvent : IEvent
    {
        public Node node;

        public void Assign(params object[] parameters)
        {
            node = (Node)parameters[0];
        }

        public void Reset()
        {
            node = default(Node);
        }
    }
}
