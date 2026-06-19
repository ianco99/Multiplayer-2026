using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.Messages.FundamentalTypes;
using NetBanana.Packets;
using NetBanana.Reflection.Events;
using System.Collections.Generic;
using System.Net;

namespace NetBanana.Messages.Handlers
{
    internal class ReplicateHandler : IMessageHandler
    {
        private Dictionary<PacketType, NetReplicate> _netReplicates = new Dictionary<PacketType, NetReplicate>()
        {
            {PacketType.ReplicateSByte, new NetReplicateSByte() },
            { PacketType.ReplicateByte, new NetReplicateByte() },
            { PacketType.ReplicateShort, new NetReplicateShort() },
            { PacketType.ReplicateUShort, new NetReplicateUShort() },
            { PacketType.ReplicateInt, new NetReplicateInt() },
            { PacketType.ReplicateUInt, new NetReplicateUInt() },
            { PacketType.ReplicateLong, new NetReplicateLong() },
            { PacketType.ReplicateULong, new NetReplicateULong() },
            { PacketType.ReplicateFloat, new NetReplicateFloat() },
            { PacketType.ReplicateDouble, new NetReplicateDouble() },
            { PacketType.ReplicateDecimal, new NetReplicateDecimal() },
            { PacketType.ReplicateBool, new NetReplicateBool() },
            { PacketType.ReplicateChar, new NetReplicateChar() },
            { PacketType.ReplicateString, new NetReplicateString() },
        };

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public void Handle(IMessage message, IPEndPoint ip)
        {
            PacketType replic = _netReplicates[message.GetPacketType()].GetReplicationType();
            
            NetBananaConsole.Log($"Handling replicate message {replic}");
            

            if (_netReplicates.TryGetValue(replic, out NetReplicate replicate))
            {
                NetBananaConsole.Log($"Found replication type for packet {replicate.GetReplicationType()}");
                replicate.LoadData(message.Serialize());
                EventBus.Raise<SetValueNodeEvent>(replicate.Path, replicate.GetReplicateValue());
            }

        }
    }
}
