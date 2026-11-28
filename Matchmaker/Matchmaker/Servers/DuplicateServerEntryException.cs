using System;

namespace Matchmaker.Servers
{
    internal sealed class DuplicateServerEntryException : Exception
    {
        public DuplicateServerEntryException(string message) : base(message)
        {
        }
    }
}
