using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace NetBanana.Sync
{
    internal sealed class ReferenceComparer : IEqualityComparer<object>
    {
        public new bool Equals(object first, object second) => ReferenceEquals(first, second);
        public int GetHashCode(object value) => RuntimeHelpers.GetHashCode(value);
    }
}
