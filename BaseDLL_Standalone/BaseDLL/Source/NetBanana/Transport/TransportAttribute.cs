using System;

namespace NetBanana.Transport
{
    [AttributeUsage(AttributeTargets.Class)]
    internal sealed class TransportAttribute : Attribute
    {
        private readonly TransportKind kind;
        public TransportKind Kind => kind;

        public TransportAttribute(TransportKind kind)
        {
            this.kind = kind;
        }
    }
}
