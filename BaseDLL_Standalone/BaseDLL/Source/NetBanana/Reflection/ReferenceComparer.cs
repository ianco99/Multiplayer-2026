using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace NetBanana.Reflection
{
    internal sealed class ReferenceComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceComparer Instance = new ReferenceComparer();

        bool IEqualityComparer<object>.Equals(object a, object b)
        {
            return ReferenceEquals(a, b);
        }

        public int GetHashCode(object obj)
        {
            return RuntimeHelpers.GetHashCode(obj);
        }
    }
}
