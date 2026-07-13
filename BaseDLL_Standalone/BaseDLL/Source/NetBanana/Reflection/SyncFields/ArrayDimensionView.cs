using System;
using System.Collections;

namespace NetBanana.Reflection
{
    internal sealed class ArrayDimensionView : ICollection
    {
        private readonly Array array;
        private readonly int[] prefix;

        public ArrayDimensionView(Array array, int[] prefix)
        {
            this.array = array;
            this.prefix = prefix;
        }

        public Array Array => array;
        public int Depth => prefix.Length;
        public int Count => array.GetLength(prefix.Length);
        public bool IsLastDimension => prefix.Length + 1 == array.Rank;
        public bool IsSynchronized => false;
        public object SyncRoot => array;

        public Type GetElementType()
        {
            return array.GetType().GetElementType();
        }

        public object GetElement(int index)
        {
            int[] indices = BuildIndices(index);

            if (IsLastDimension)
                return array.GetValue(indices);

            return new ArrayDimensionView(array, indices);
        }

        public void SetElement(int index, object value)
        {
            array.SetValue(value, BuildIndices(index));
        }

        private int[] BuildIndices(int index)
        {
            int[] indices = new int[prefix.Length + 1];

            for (int i = 0; i < prefix.Length; i++)
            {
                indices[i] = prefix[i];
            }

            indices[prefix.Length] = index;

            return indices;
        }

        public void CopyTo(Array destination, int index)
        {
            int count = Count;

            for (int i = 0; i < count; i++)
            {
                destination.SetValue(GetElement(i), index + i);
            }
        }

        public IEnumerator GetEnumerator()
        {
            int count = Count;

            for (int i = 0; i < count; i++)
            {
                yield return GetElement(i);
            }
        }
    }
}
