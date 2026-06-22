using NetBanana.Packets;
using System;

namespace NetBanana.Reflection
{
    [AttributeUsage(AttributeTargets.Method)]
    public class RPCAttribute : Attribute
    {
        public int id;
        public PacketMetadata metadata;

        public RPCAttribute(int id, PacketMetadata metadata = PacketMetadata.Important)
        {
            this.id = id;
            this.metadata = metadata;
        }
    }
}
