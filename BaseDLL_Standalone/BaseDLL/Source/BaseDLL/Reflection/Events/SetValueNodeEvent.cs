using ianco99.ToolBox.Events;
using System.Collections.Generic;

namespace NetBanana.Reflection.Events
{
    internal struct SetValueNodeEvent : IEvent
    {
        public List<int> path;
        public object newValue;
        
        public void Assign(params object[] parameters)
        {
            path = (List<int>)parameters[0];
            newValue = parameters[1];
        }

        public void Reset()
        {
            path = default;
            newValue = default;
        }
    }
}
