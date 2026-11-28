using System;

namespace Shooter.Architecture.Data
{
    public sealed class BrokenGameDataException : Exception
    {
        public BrokenGameDataException(string message) : base(message)
        {
        }
    }
}
