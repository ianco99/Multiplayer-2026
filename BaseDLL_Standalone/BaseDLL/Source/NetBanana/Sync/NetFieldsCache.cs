using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ianco99.ToolBox.Services;

namespace NetBanana.Sync
{
    internal sealed class NetFieldsCache : IService
    {
        private const string CLEAR_METHOD_NAME = "Clear";
        private const string ENQUEUE_METHOD_NAME = "Enqueue";
        private const string PUSH_METHOD_NAME = "Push";

        public bool IsPersistance => false;

        private static readonly HashSet<Type> primitiveTypes = new HashSet<Type>
        {
            typeof(sbyte), typeof(byte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long),
            typeof(ulong), typeof(float), typeof(double), typeof(decimal), typeof(bool), typeof(char), typeof(string),
        };

        private readonly Dictionary<Type, List<NetField>> fieldsByType;
        private readonly Dictionary<Type, Dictionary<uint, NetField>> fieldByIDByType;
        private readonly Dictionary<Type, NetValueKind> kindByType;
        private readonly Dictionary<Type, MethodInfo> clearMethodByType;
        private readonly Dictionary<Type, MethodInfo> addMethodByType;
        private readonly HashSet<Type> validatedTypes;
        private readonly object cacheLock;

        public NetFieldsCache()
        {
            fieldsByType = new Dictionary<Type, List<NetField>>();
            fieldByIDByType = new Dictionary<Type, Dictionary<uint, NetField>>();
            kindByType = new Dictionary<Type, NetValueKind>();
            clearMethodByType = new Dictionary<Type, MethodInfo>();
            addMethodByType = new Dictionary<Type, MethodInfo>();
            validatedTypes = new HashSet<Type>();
            cacheLock = new object();
        }

        public bool IsPrimitive(Type type) => primitiveTypes.Contains(type) || type.IsEnum;

        public NetValueKind GetKind(Type type)
        {
            lock (cacheLock)
            {
                if (kindByType.TryGetValue(type, out NetValueKind cachedKind))
                    return cachedKind;

                NetValueKind kind = ClassifyType(type);
                kindByType.Add(type, kind);
                return kind;
            }
        }

        public IReadOnlyList<NetField> GetFields(Type type)
        {
            lock (cacheLock)
            {
                if (fieldsByType.TryGetValue(type, out List<NetField> cachedFields))
                    return cachedFields;

                List<NetField> fields = ScanFields(type);
                Dictionary<uint, NetField> fieldByID = new Dictionary<uint, NetField>();

                for (int i = 0; i < fields.Count; i++)
                {
                    fieldByID.Add(fields[i].ID, fields[i]);
                }

                fieldsByType.Add(type, fields);
                fieldByIDByType.Add(type, fieldByID);
                return fields;
            }
        }

        public bool TryGetField(Type type, uint id, out NetField field)
        {
            GetFields(type);

            lock (cacheLock)
            {
                return fieldByIDByType[type].TryGetValue(id, out field);
            }
        }

        public Type GetElementType(Type collectionType)
        {
            if (collectionType.IsArray)
                return collectionType.GetElementType();

            return collectionType.GetGenericArguments()[0];
        }

        public Type GetDictionaryKeyType(Type dictionaryType) => dictionaryType.GetGenericArguments()[0];
        public Type GetDictionaryValueType(Type dictionaryType) => dictionaryType.GetGenericArguments()[1];

        public void Validate(Type rootType)
        {
            ValidateType(rootType, rootType.Name, new List<Type>());
        }

        public object CreateInstance(Type type)
        {
            if (type == typeof(string))
                return string.Empty;

            if (type.IsArray)
                return Array.CreateInstance(type.GetElementType(), new int[type.GetArrayRank()]);

            return Activator.CreateInstance(type, true);
        }

        public object DefaultOf(Type type)
        {
            if (type.IsValueType)
                return Activator.CreateInstance(type);

            return null;
        }

        public void RebuildSequence(object collection, NetValueKind kind, List<object> itemsInEnumerationOrder)
        {
            Type collectionType = collection.GetType();
            MethodInfo clearMethod = GetCollectionMethod(clearMethodByType, collectionType, CLEAR_METHOD_NAME);
            MethodInfo addMethod = GetCollectionMethod(addMethodByType, collectionType, kind == NetValueKind.Stack ? PUSH_METHOD_NAME : ENQUEUE_METHOD_NAME);
            object[] arguments = new object[1];

            clearMethod.Invoke(collection, null);

            if (kind == NetValueKind.Stack)
            {
                for (int i = itemsInEnumerationOrder.Count - 1; i >= 0; i--)
                {
                    arguments[0] = itemsInEnumerationOrder[i];
                    addMethod.Invoke(collection, arguments);
                }

                return;
            }

            for (int i = 0; i < itemsInEnumerationOrder.Count; i++)
            {
                arguments[0] = itemsInEnumerationOrder[i];
                addMethod.Invoke(collection, arguments);
            }
        }

        public void CopyItems(object collection, List<object> items)
        {
            items.Clear();

            foreach (object item in (IEnumerable)collection)
            {
                items.Add(item);
            }
        }

        private MethodInfo GetCollectionMethod(Dictionary<Type, MethodInfo> methodByType, Type collectionType, string methodName)
        {
            lock (cacheLock)
            {
                if (methodByType.TryGetValue(collectionType, out MethodInfo cachedMethod))
                    return cachedMethod;

                MethodInfo method = collectionType.GetMethod(methodName);
                methodByType.Add(collectionType, method);
                return method;
            }
        }

        private NetValueKind ClassifyType(Type type)
        {
            if (IsPrimitive(type))
                return NetValueKind.Primitive;

            if (type.IsArray)
                return NetValueKind.Array;

            if (type.IsGenericType)
            {
                Type definition = type.GetGenericTypeDefinition();

                if (definition == typeof(List<>))
                    return NetValueKind.List;

                if (definition == typeof(Queue<>))
                    return NetValueKind.Queue;

                if (definition == typeof(Stack<>))
                    return NetValueKind.Stack;

                if (definition == typeof(Dictionary<,>))
                    return NetValueKind.Dictionary;

                return NetValueKind.Unsupported;
            }

            if (type.IsInterface || type.IsAbstract || type.IsPointer || type == typeof(object) || typeof(Delegate).IsAssignableFrom(type))
                return NetValueKind.Unsupported;

            return NetValueKind.Composite;
        }

        private List<NetField> ScanFields(Type type)
        {
            List<NetField> fields = new List<NetField>();
            Dictionary<uint, FieldInfo> fieldInfoByID = new Dictionary<uint, FieldInfo>();
            Type currentType = type;

            while (currentType != null && currentType != typeof(object) && currentType != typeof(ValueType))
            {
                FieldInfo[] declaredFields = currentType.GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance | BindingFlags.DeclaredOnly);

                for (int i = 0; i < declaredFields.Length; i++)
                {
                    NetAttribute attribute = declaredFields[i].GetCustomAttribute<NetAttribute>();

                    if (attribute == null)
                        continue;

                    if (attribute.ID >= SyncPath.FIRST_RESERVED_SEGMENT)
                        throw new UnsupportedNetworkTypeException($"{type.Name}.{declaredFields[i].Name} uses reserved id {attribute.ID}");

                    if (fieldInfoByID.TryGetValue(attribute.ID, out FieldInfo existingField))
                        throw new DuplicateNetworkIDException($"[Net({attribute.ID})] is used by {existingField.DeclaringType.Name}.{existingField.Name} and {declaredFields[i].DeclaringType.Name}.{declaredFields[i].Name}");

                    fieldInfoByID.Add(attribute.ID, declaredFields[i]);
                    fields.Add(new NetField(declaredFields[i], attribute.ID, attribute.Metadata));
                }

                currentType = currentType.BaseType;
            }

            fields.Sort(CompareFieldsByID);
            return fields;
        }

        private void ValidateType(Type type, string location, List<Type> compositeChain)
        {
            NetValueKind kind = GetKind(type);

            if (kind == NetValueKind.Primitive)
                return;

            if (kind == NetValueKind.Unsupported)
                throw new UnsupportedNetworkTypeException($"{location} has unsupported network type {type.Name}");

            if (kind == NetValueKind.Array || kind == NetValueKind.List || kind == NetValueKind.Queue || kind == NetValueKind.Stack)
            {
                ValidateType(GetElementType(type), location + "[]", compositeChain);
                return;
            }

            if (kind == NetValueKind.Dictionary)
            {
                Type keyType = GetDictionaryKeyType(type);
                NetValueKind keyKind = GetKind(keyType);

                if (keyKind != NetValueKind.Primitive && !(keyKind == NetValueKind.Composite && keyType.IsValueType))
                    throw new UnsupportedNetworkTypeException($"{location} uses dictionary key {keyType.Name}; keys must be primitive, enum, string or struct");

                ValidateType(keyType, location + ".Key", compositeChain);
                ValidateType(GetDictionaryValueType(type), location + ".Value", compositeChain);
                return;
            }

            if (compositeChain.Contains(type))
                throw new CircularNetworkReferenceException($"{location} creates a circular network reference through {type.Name}");

            if (!type.IsValueType && type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null) == null)
                throw new MissingParameterlessConstructorException($"{type.Name} needs a parameterless constructor to be created by the network");

            lock (cacheLock)
            {
                if (validatedTypes.Contains(type))
                    return;
            }

            compositeChain.Add(type);
            IReadOnlyList<NetField> fields = GetFields(type);

            for (int i = 0; i < fields.Count; i++)
            {
                ValidateType(fields[i].FieldType, $"{type.Name}.{fields[i].FieldInfo.Name}", compositeChain);
            }

            compositeChain.RemoveAt(compositeChain.Count - 1);

            lock (cacheLock)
            {
                validatedTypes.Add(type);
            }
        }

        private static int CompareFieldsByID(NetField first, NetField second) => first.ID.CompareTo(second.ID);
    }
}
