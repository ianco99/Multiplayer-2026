using System;
using System.Collections;
using System.Collections.Generic;

namespace NetBanana.Reflection
{
    internal static class NetArrayUtility
    {
        public static bool IsArrayLike(object collection)
        {
            return collection is Array || collection is ArrayDimensionView;
        }

        public static Array EnsureShape(Array existing, Type arrayType, List<int> path, int pathIndex)
        {
            int rank = arrayType.GetArrayRank();
            Type elementType = arrayType.GetElementType();

            int[] lengths = new int[rank];
            bool alreadyFits = existing != null;

            for (int dimension = 0; dimension < rank; dimension++)
            {
                int coordinateIndex = pathIndex + 1 + dimension;
                int required = coordinateIndex < path.Count ? path[coordinateIndex] + 1 : 0;
                int current = existing != null ? existing.GetLength(dimension) : 0;

                lengths[dimension] = current > required ? current : required;

                if (lengths[dimension] != current)
                    alreadyFits = false;
            }

            if (alreadyFits)
                return existing;

            Array grown = Array.CreateInstance(elementType, lengths);

            CopyInto(existing, grown, rank);

            return grown;
        }

        private static void CopyInto(Array source, Array destination, int rank)
        {
            if (source == null)
                return;

            int total = 1;

            for (int dimension = 0; dimension < rank; dimension++)
            {
                total *= source.GetLength(dimension);
            }

            int[] indices = new int[rank];

            for (int i = 0; i < total; i++)
            {
                destination.SetValue(source.GetValue(indices), indices);
                Advance(indices, source, rank);
            }
        }

        private static void Advance(int[] indices, Array source, int rank)
        {
            for (int dimension = rank - 1; dimension >= 0; dimension--)
            {
                indices[dimension]++;

                if (indices[dimension] < source.GetLength(dimension))
                    return;

                indices[dimension] = 0;
            }
        }

        public static Type GetDeclaredElementType(object collection)
        {
            if (collection is ArrayDimensionView view)
                return view.GetElementType();

            if (collection is Array array)
                return array.GetType().GetElementType();

            Type[] genericArguments = collection.GetType().GetGenericArguments();

            if (collection is IDictionary)
                return genericArguments.Length > 1 ? genericArguments[1] : null;

            return genericArguments.Length > 0 ? genericArguments[0] : null;
        }

        public static object Coerce(object value, Type declaredElementType)
        {
            if (value == null || declaredElementType == null)
                return value;

            if (declaredElementType.IsEnum)
                return Enum.ToObject(declaredElementType, value);

            if (declaredElementType.IsInstanceOfType(value))
                return value;

            if (value is IConvertible && typeof(IConvertible).IsAssignableFrom(declaredElementType))
                return Convert.ChangeType(value, declaredElementType);

            return value;
        }
    }
}
