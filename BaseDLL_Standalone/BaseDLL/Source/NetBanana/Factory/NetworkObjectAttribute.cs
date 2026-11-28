using System;

namespace NetBanana.Factory
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class NetworkObjectAttribute : Attribute
    {
        private readonly int typeID;
        public int TypeID => typeID;

        public NetworkObjectAttribute(int typeID)
        {
            this.typeID = typeID;
        }
    }
}
