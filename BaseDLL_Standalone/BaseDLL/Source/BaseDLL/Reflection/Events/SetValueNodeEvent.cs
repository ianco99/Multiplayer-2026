using ianco99.ToolBox.Events;
using NetBanana.Reflection;
using System.Collections.Generic;

namespace BaseDLL.Source.BaseDLL.Reflection.Events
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
