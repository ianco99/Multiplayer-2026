using System;
using System.Reflection;
using NetBanana.Packets;

namespace NetBanana.Sync
{
    internal sealed class NetField
    {
        private readonly FieldInfo fieldInfo;
        private readonly uint id;
        private readonly PacketMetadata metadata;

        public FieldInfo FieldInfo => fieldInfo;
        public uint ID => id;
        public PacketMetadata Metadata => metadata;
        public Type FieldType => fieldInfo.FieldType;

        public NetField(FieldInfo fieldInfo, uint id, PacketMetadata metadata)
        {
            this.fieldInfo = fieldInfo;
            this.id = id;
            this.metadata = metadata;
        }

        public object GetValue(object instance) => fieldInfo.GetValue(instance);

        public void SetValue(object instance, object value)
        {
            fieldInfo.SetValue(instance, value);
        }
    }
}
