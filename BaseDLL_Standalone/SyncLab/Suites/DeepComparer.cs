using System;
using System.Collections;
using System.Collections.Generic;
using ianco99.ToolBox.Services;
using NetBanana.Sync;

namespace SyncLab.Suites
{
    public sealed class DeepComparer
    {
        private NetFieldsCache NetFieldsCache => ServiceProvider.Instance.GetService<NetFieldsCache>();

        private string firstDifference;

        public string FirstDifference => firstDifference;

        public bool AreEqual(object first, object second, Type declaredType)
        {
            firstDifference = null;
            return Compare(first, second, declaredType, declaredType.Name);
        }

        private bool Compare(object first, object second, Type declaredType, string location)
        {
            if (first == null || second == null)
            {
                if (first == null && second == null)
                    return true;

                return Fail(location, $"one side is null ({first ?? "null"} vs {second ?? "null"})");
            }

            NetValueKind kind = NetFieldsCache.GetKind(declaredType);

            if (kind == NetValueKind.Primitive)
                return first.Equals(second) || Fail(location, $"{first} vs {second}");

            if (kind == NetValueKind.Composite)
            {
                IReadOnlyList<NetField> fields = NetFieldsCache.GetFields(declaredType);

                for (int i = 0; i < fields.Count; i++)
                {
                    if (!Compare(fields[i].GetValue(first), fields[i].GetValue(second), fields[i].FieldType, location + "." + fields[i].FieldInfo.Name))
                        return false;
                }

                return true;
            }

            if (kind == NetValueKind.Array)
                return CompareArrays((Array)first, (Array)second, declaredType.GetElementType(), location);

            if (kind == NetValueKind.Dictionary)
                return CompareDictionaries((IDictionary)first, (IDictionary)second, declaredType, location);

            List<object> firstItems = new List<object>();
            List<object> secondItems = new List<object>();
            NetFieldsCache.CopyItems(first, firstItems);
            NetFieldsCache.CopyItems(second, secondItems);

            if (firstItems.Count != secondItems.Count)
                return Fail(location, $"count {firstItems.Count} vs {secondItems.Count}");

            Type elementType = NetFieldsCache.GetElementType(declaredType);

            for (int i = 0; i < firstItems.Count; i++)
            {
                if (!Compare(firstItems[i], secondItems[i], elementType, $"{location}[{i}]"))
                    return false;
            }

            return true;
        }

        private bool CompareArrays(Array first, Array second, Type elementType, string location)
        {
            if (first.Rank != second.Rank)
                return Fail(location, "rank differs");

            for (int dimension = 0; dimension < first.Rank; dimension++)
            {
                if (first.GetLength(dimension) != second.GetLength(dimension))
                    return Fail(location, $"dimension {dimension} length {first.GetLength(dimension)} vs {second.GetLength(dimension)}");
            }

            int[] indices = new int[first.Rank];
            return CompareArrayDimension(first, second, elementType, location, indices, 0);
        }

        private bool CompareArrayDimension(Array first, Array second, Type elementType, string location, int[] indices, int dimension)
        {
            for (int i = 0; i < first.GetLength(dimension); i++)
            {
                indices[dimension] = i;

                if (dimension == first.Rank - 1)
                {
                    if (!Compare(first.GetValue(indices), second.GetValue(indices), elementType, $"{location}[{string.Join(",", indices)}]"))
                        return false;
                }
                else if (!CompareArrayDimension(first, second, elementType, location, indices, dimension + 1))
                {
                    return false;
                }
            }

            return true;
        }

        private bool CompareDictionaries(IDictionary first, IDictionary second, Type declaredType, string location)
        {
            if (first.Count != second.Count)
                return Fail(location, $"count {first.Count} vs {second.Count}");

            Type valueType = NetFieldsCache.GetDictionaryValueType(declaredType);

            foreach (DictionaryEntry entry in first)
            {
                if (!second.Contains(entry.Key))
                    return Fail(location, $"missing key {entry.Key}");

                if (!Compare(entry.Value, second[entry.Key], valueType, $"{location}[{entry.Key}]"))
                    return false;
            }

            return true;
        }

        private bool Fail(string location, string detail)
        {
            firstDifference = $"{location}: {detail}";
            return false;
        }
    }
}
