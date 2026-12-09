using System;

namespace NetBanana.Factory
{
    public sealed class UnknownNetworkTypeException : Exception
    {
        public UnknownNetworkTypeException(string message) : base(message)
        {
        }
    }
}
