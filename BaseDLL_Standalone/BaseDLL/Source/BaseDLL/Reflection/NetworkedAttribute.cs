using System;

namespace NetBanana.Reflection
{
    public class NetAttribute : Attribute
    {
        public int id;

        public NetAttribute(int id)
        {
            this.id = id;
        }
    }
}
