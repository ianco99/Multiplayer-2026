using System;
using NetBanana.Packets;

namespace NetBanana.Sync
{
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class NetAttribute : Attribute
    {
        private readonly uint id;
        private readonly PacketMetadata metadata;

        public uint ID => id;
        public PacketMetadata Metadata => metadata;

        public NetAttribute(uint id, PacketMetadata metadata = PacketMetadata.Important)
        {
            this.id = id;
            this.metadata = metadata;
        }
    }
}
