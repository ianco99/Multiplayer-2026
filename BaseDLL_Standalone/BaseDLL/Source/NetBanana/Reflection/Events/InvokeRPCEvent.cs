using ianco99.ToolBox.Events;
using System.Collections.Generic;

namespace NetBanana.Reflection.Events
{
    internal struct InvokeRPCEvent : IEvent
    {
        public List<int> path;
        public int rpcId;
        public byte[] args;

        public void Assign(params object[] parameters)
        {
            path = (List<int>)parameters[0];
            rpcId = (int)parameters[1];
            args = (byte[])parameters[2];
        }

        public void Reset()
        {
            path = default;
            rpcId = default;
            args = default;
        }
    }
}
