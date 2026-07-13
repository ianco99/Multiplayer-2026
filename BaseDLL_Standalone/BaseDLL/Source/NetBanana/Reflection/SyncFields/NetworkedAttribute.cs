using NetBanana.Packets;
using System;

namespace NetBanana.Reflection
{
    public class NetAttribute : Attribute
    {
        public int id;
        public PacketMetadata metadata;

        public NetAttribute(int id, PacketMetadata metadata = PacketMetadata.Important)
        {
            this.id = id;
            this.metadata = metadata;
        }
    }
}
