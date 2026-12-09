using System;
using System.Reflection;
using NetBanana.Packets;
using NetBanana.Sync;

namespace NetBanana.RPC
{
    internal sealed class RPCDescriptor
    {
        private readonly MethodInfo method;
        private readonly uint id;
        private readonly RPCTarget target;
        private readonly PacketMetadata metadata;
        private readonly Type[] parameterTypes;

        public MethodInfo Method => method;
        public uint ID => id;
        public RPCTarget Target => target;
        public PacketMetadata Metadata => metadata;
        public Type[] ParameterTypes => parameterTypes;
        public DeliveryTier Tier => NetworkPacket.ResolveTier(metadata);
        public bool IsImportant => Tier == DeliveryTier.Important || Tier == DeliveryTier.ImportantSortable || Tier == DeliveryTier.Critical;

        public RPCDescriptor(MethodInfo method, uint id, RPCTarget target, PacketMetadata metadata, Type[] parameterTypes)
        {
            this.method = method;
            this.id = id;
            this.target = target;
            this.metadata = metadata;
            this.parameterTypes = parameterTypes;
        }
    }
}
