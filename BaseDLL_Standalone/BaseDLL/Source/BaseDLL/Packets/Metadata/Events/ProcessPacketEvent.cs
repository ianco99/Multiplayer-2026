using ianco99.ToolBox.Events;
using NetBanana.Packets;
using System;

namespace BaseDLL.Source.BaseDLL.Events
{
    public struct ProcessPacketEvent<T> : IEvent where T : IMessage
    {
        public T message;
        public NetworkPacket packet;
        public void Assign(params object[] parameters)
        {
            message = (T)parameters[0];
            packet = (NetworkPacket)parameters[1];
        }

        public void Reset()
        {
            message = default;
            packet = default;
        }
    }
}
