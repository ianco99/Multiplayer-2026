using BaseDLL.Source.BaseDLL.Entity.Events;
using ianco99.ToolBox.DataFlow;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Logs;
using NetBanana.Packets;
using NetBanana.Reflection.Events;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace NetBanana.Reflection
{

    internal class SnapshotTaker : IService, ITickable
    {
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        public bool IsPersistance => true;
        private Dictionary<int, (Node, object, int)> _roots = new Dictionary<int, (Node, object, int)>();

        private static int rootIndex = int.MinValue;

        private float elapsed = 0;
        public SnapshotTaker()
        {
            EventBus.Subscribe<StartRootEvent>(TakeSnapshot);
            EventBus.Subscribe<SetValueNodeEvent>(TravelGraph);
        }

        public void TakeSnapshot(in StartRootEvent startRootEvent)
        {
            rootIndex++;
            Node root = new Node(rootIndex);

            HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);
            visited.Add(startRootEvent.rootObject);

            Inspect(startRootEvent.rootObject, startRootEvent.rootType, root, visited);

            _roots.Add(root.Id, (root, startRootEvent.rootObject, startRootEvent.ownerClientId));

            EventBus.Raise<DebugRootEvent>(root);

            NetBananaConsole.Error(root.ToString());
        }

        private void Inspect(object currentInstance, Type currentType, Node parentNode, HashSet<object> visited)
        {
            if (currentInstance == null)
                return;

            foreach (FieldInfo field in GetAllFields(currentType))
            {
                NetAttribute netAttribute = field.GetCustomAttribute<NetAttribute>();

                if (netAttribute == null)
                    continue;

                object value = field.GetValue(currentInstance);

                Node newNode = BuildFieldNode(netAttribute.id, field, value, visited);

                parentNode.AddChild(newNode);
            }
        }

        private Node BuildFieldNode(int id, FieldInfo field, object value, HashSet<object> visited)
        {
            PacketMetadata metadata = GetFieldMetadata(field);

            if (IsPrimitiveLike(field.FieldType))
            {
                Node leafNode = value == null
                    ? new Node(id, true, field)
                    : new Node(id, value.GetHashCode(), field);
                leafNode.Metadata = metadata;
                return leafNode;
            }

            if (value == null)
            {
                Node nullNode = new Node(id, true, field);
                nullNode.Metadata = metadata;
                return nullNode;
            }

            if (!field.FieldType.IsValueType && (IsRegisteredRoot(value) || !visited.Add(value)))
            {
                Node refNode = new Node(id, true, field);
                refNode.Metadata = metadata;
                return refNode;
            }

            if (IsCollectionType(field.FieldType))
            {
                Node collectionNode = new Node(id, field);
                collectionNode.Metadata = metadata;
                collectionNode.SetCollection(GetCollectionCount(value));
                InspectCollection(collectionNode, value, visited, metadata);
                return collectionNode;
            }

            Node branchNode = new Node(id, field);
            branchNode.Metadata = metadata;
            Inspect(value, field.FieldType, branchNode, visited);
            return branchNode;
        }

        private static PacketMetadata GetFieldMetadata(FieldInfo field)
        {
            NetAttribute netAttribute = field.GetCustomAttribute<NetAttribute>();
            return netAttribute != null ? netAttribute.metadata : PacketMetadata.Important;
        }

        private void InspectCollection(Node collectionNode, object collection, HashSet<object> visited, PacketMetadata metadata)
        {
            if (collection is IDictionary dictionary)
            {
                IDictionaryEnumerator enumerator = dictionary.GetEnumerator();

                while (enumerator.MoveNext())
                {
                    int key = Convert.ToInt32(enumerator.Key);
                    Node elementNode = BuildElementNode(key, enumerator.Value, visited, metadata);
                    collectionNode.AddChild(elementNode);
                }

                return;
            }

            if (NetArrayUtility.IsArrayLike(collection))
            {
                int dimensionLength = GetCollectionCount(collection);

                for (int i = 0; i < dimensionLength; i++)
                {
                    Node arrayElementNode = BuildElementNode(i, GetElementAt(collection, i), visited, metadata);
                    collectionNode.AddChild(arrayElementNode);
                }

                return;
            }

            int index = 0;

            foreach (object item in (IEnumerable)collection)
            {
                Node elementNode = BuildElementNode(index, item, visited, metadata);
                collectionNode.AddChild(elementNode);
                index++;
            }
        }

        private Node BuildElementNode(int index, object elementValue, HashSet<object> visited, PacketMetadata metadata)
        {
            Node node = Node.CreateElement(index);
            node.Metadata = metadata;

            if (elementValue == null)
            {
                node.MarkNull();
                return node;
            }

            Type elementType = elementValue.GetType();

            if (IsPrimitiveLike(elementType))
            {
                node.SetLeaf(elementValue.GetHashCode());
                return node;
            }

            if (!elementType.IsValueType && (IsRegisteredRoot(elementValue) || !visited.Add(elementValue)))
            {
                node.MarkNull();
                return node;
            }

            if (IsCollectionType(elementType))
            {
                node.SetCollection(GetCollectionCount(elementValue));
                InspectCollection(node, elementValue, visited, metadata);
                return node;
            }

            node.SetBranch();
            Inspect(elementValue, elementType, node, visited);
            return node;
        }

        private void RebuildNode(Node node, object value, Type declaredType, HashSet<object> visited)
        {
            if (IsPrimitiveLike(declaredType))
            {
                node.SetLeaf(value.GetHashCode());
                return;
            }

            if (!declaredType.IsValueType && (IsRegisteredRoot(value) || !visited.Add(value)))
            {
                node.MarkNull();
                return;
            }

            if (IsCollectionType(declaredType))
            {
                node.SetCollection(GetCollectionCount(value));
                InspectCollection(node, value, visited, node.Metadata);
                return;
            }

            node.SetBranch();
            Inspect(value, declaredType, node, visited);
        }

        private static bool IsPrimitiveLike(Type type)
        {
            return (type.IsPrimitive || type.IsEnum || type == typeof(string)) && type != typeof(Array);
        }

        private static bool IsCollectionType(Type type)
        {
            foreach (Type item in type.GetInterfaces())
            {
                if (item == typeof(ICollection))
                    return true;
            }

            return false;
        }

        private static int GetCollectionCount(object value)
        {
            if (value is ArrayDimensionView view)
                return view.Count;

            if (value is Array array)
                return array.GetLength(0);

            return ((ICollection)value).Count;
        }

        private static object GetElementAt(object collection, int index)
        {
            if (collection is ArrayDimensionView view)
                return index < view.Count ? view.GetElement(index) : null;

            if (collection is Array array)
            {
                if (index >= array.GetLength(0))
                    return null;

                if (array.Rank > 1)
                    return new ArrayDimensionView(array, new int[] { index });

                return array.GetValue(index);
            }

            if (collection is IDictionary dictionary)
            {
                object key = ConvertKey(dictionary, index);
                return dictionary.Contains(key) ? dictionary[key] : null;
            }

            int i = 0;

            foreach (object item in (IEnumerable)collection)
            {
                if (i == index)
                    return item;

                i++;
            }

            return null;
        }

        private static void SetElementAt(object collection, int index, object newValue)
        {
            object value = NetArrayUtility.Coerce(newValue, NetArrayUtility.GetDeclaredElementType(collection));

            if (collection is ArrayDimensionView view)
            {
                view.SetElement(index, value);
                return;
            }

            if (collection is Array array)
            {
                array.SetValue(value, index);
                return;
            }

            if (collection is IDictionary dictionary)
            {
                object key = ConvertKey(dictionary, index);
                dictionary[key] = value;
                return;
            }

            if (collection is IList list)
            {
                list[index] = value;
            }
        }

        private static object ConvertKey(IDictionary dictionary, int index)
        {
            Type keyType = dictionary.GetType().GetGenericArguments()[0];
            return Convert.ChangeType(index, keyType);
        }

        private static object ResolveNodeValue(Node node, object incomingInstance)
        {
            if (node.IsRoot)
                return incomingInstance;

            if (node.IsElement)
                return GetElementAt(incomingInstance, node.ElementIndex);

            return node.FieldInfo.GetValue(incomingInstance);
        }

        private void ReconcileCollection(Node collectionNode, object collection, int newCount, List<int> path, int ownerId)
        {
            if (collection is IDictionary dictionary)
            {
                ReconcileDictionary(collectionNode, dictionary, path, ownerId);
                return;
            }

            int oldCount = collectionNode.TrackedCount;

            if (newCount > oldCount)
            {
                HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);

                for (int index = oldCount; index < newCount; index++)
                {
                    object elementValue = GetElementAt(collection, index);
                    Node elementNode = BuildElementNode(index, elementValue, visited, collectionNode.Metadata);
                    collectionNode.AddChild(elementNode);

                    path.Add(elementNode.Id);
                    PushAllLeaves(elementNode, elementValue, path, ownerId);
                    path.RemoveAt(path.Count - 1);
                }
            }
            else if (newCount < oldCount)
            {
                for (int index = newCount; index < oldCount; index++)
                {
                    collectionNode.RemoveChild(index);
                }
            }
        }

        private void ReconcileDictionary(Node collectionNode, IDictionary dictionary, List<int> path, int ownerId)
        {
            HashSet<int> liveKeys = new HashSet<int>();
            IDictionaryEnumerator enumerator = dictionary.GetEnumerator();

            while (enumerator.MoveNext())
            {
                int key = Convert.ToInt32(enumerator.Key);
                liveKeys.Add(key);

                if (!collectionNode.TryGetChild(key, out Node _))
                {
                    HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);
                    Node elementNode = BuildElementNode(key, enumerator.Value, visited, collectionNode.Metadata);
                    collectionNode.AddChild(elementNode);

                    path.Add(elementNode.Id);
                    PushAllLeaves(elementNode, enumerator.Value, path, ownerId);
                    path.RemoveAt(path.Count - 1);
                }
            }

            List<Node> existingChildren = new List<Node>(collectionNode.GetChildren());

            foreach (Node child in existingChildren)
            {
                if (!liveKeys.Contains(child.Id))
                {
                    collectionNode.RemoveChild(child.Id);
                }
            }
        }

        private static List<FieldInfo> GetAllFields(Type type)
        {
            List<FieldInfo> fields = new List<FieldInfo>();

            Type current = type;
            while (current != null && current != typeof(object))
            {
                FieldInfo[] declared = current.GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                                                         BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);

                for (int i = 0; i < declared.Length; i++)
                {
                    fields.Add(declared[i]);
                }

                current = current.BaseType;
            }

            return fields;
        }

        private bool IsRegisteredRoot(object instance)
        {
            foreach (KeyValuePair<int, (Node, object, int)> root in _roots)
            {
                if (ReferenceEquals(root.Value.Item2, instance))
                    return true;
            }

            return false;
        }

        public bool TryGetInstancePath(object target, out List<int> path)
        {
            path = new List<int>();

            if (target == null)
                return false;

            foreach (KeyValuePair<int, (Node, object, int)> root in _roots)
            {
                if (ReferenceEquals(root.Value.Item2, target))
                {
                    path.Add(root.Key);
                    return true;
                }
            }

            foreach (KeyValuePair<int, (Node, object, int)> root in _roots)
            {
                path.Clear();
                path.Add(root.Key);

                HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);
                visited.Add(root.Value.Item2);

                if (SearchInstance(root.Value.Item2, target, path, visited))
                    return true;
            }

            path = null;
            return false;
        }

        private bool SearchInstance(object instance, object target, List<int> path, HashSet<object> visited)
        {
            foreach (FieldInfo field in GetAllFields(instance.GetType()))
            {
                NetAttribute netAttribute = field.GetCustomAttribute<NetAttribute>();

                if (netAttribute == null)
                    continue;

                if (field.FieldType.IsPrimitive || field.FieldType.IsEnum || field.FieldType == typeof(string))
                    continue;

                object child = field.GetValue(instance);

                if (child == null)
                    continue;

                if (ReferenceEquals(child, target))
                {
                    path.Add(netAttribute.id);
                    return true;
                }

                if (!field.FieldType.IsValueType)
                {
                    if (IsRegisteredRoot(child))
                        continue;

                    if (!visited.Add(child))
                        continue;
                }

                path.Add(netAttribute.id);

                if (SearchInstance(child, target, path, visited))
                    return true;

                path.RemoveAt(path.Count - 1);
            }

            return false;
        }

        public int GetRootOwner(int rootId)
        {
            if (_roots.TryGetValue(rootId, out (Node, object, int) root))
                return root.Item3;

            return -1;
        }

        public object ResolveInstancePath(List<int> path)
        {
            if (path == null || path.Count == 0)
                return null;

            if (!_roots.TryGetValue(path[0], out (Node, object, int) root))
                return null;

            object current = root.Item2;

            for (int i = 1; i < path.Count; i++)
            {
                current = GetNetChild(current, path[i]);

                if (current == null)
                    return null;
            }

            return current;
        }

        private object GetNetChild(object instance, int netId)
        {
            foreach (FieldInfo field in GetAllFields(instance.GetType()))
            {
                NetAttribute netAttribute = field.GetCustomAttribute<NetAttribute>();

                if (netAttribute != null && netAttribute.id == netId)
                    return field.GetValue(instance);
            }

            return null;
        }

        public void Tick(float deltaTime)
        {
            elapsed += deltaTime;

            if (elapsed >= 0)
            {
                elapsed = 0;

                foreach (KeyValuePair<int, (Node, object, int)> root in _roots)
                {
                    List<int> path = new List<int>();
                    RunNode(root.Value.Item1, root.Value.Item2, path, root.Value.Item3);
                }
            }

        }

        private void RunNode(Node node, object incomingInstance, List<int> path, int ownerId)
        {
            path.Add(node.Id);

            object value = ResolveNodeValue(node, incomingInstance);

            if (node.IsRoot)
            {
                foreach (Node child in node.GetChildren())
                {
                    RunNode(child, value, path, ownerId);
                }
            }
            else if (value == null && !node.IsNull)
            {
                node.MarkNull();
            }
            else if (value != null && node.IsNull)
            {
                Type declaredType = node.FieldInfo != null ? node.FieldInfo.FieldType : value.GetType();

                HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);

                RebuildNode(node, value, declaredType, visited);

                PushAllLeaves(node, value, path, ownerId);
            }
            else if (value == null && node.IsNull)
            {
            }
            else if (node.IsCollection)
            {
                int count = GetCollectionCount(value);

                if (count != node.TrackedCount)
                {
                    ReconcileCollection(node, value, count, path, ownerId);
                    node.TrackedCount = count;
                }

                foreach (Node child in node.GetChildren())
                {
                    RunNode(child, value, path, ownerId);
                }
            }
            else if (node.IsLeaf)
            {
                int newValueHash = value.GetHashCode();

                if (node.HashValue != newValueHash)
                {
                    node.HashValue = newValueHash;

                    if (NetworkService.CanOriginateSync(ownerId))
                    {
                        Type valueType = node.FieldInfo != null ? node.FieldInfo.FieldType : value.GetType();
                        NetworkService.ReplicateValuePacket(path, value, valueType, node.Metadata);
                    }
                }
            }
            else
            {
                foreach (Node child in node.GetChildren())
                {
                    RunNode(child, value, path, ownerId);
                }
            }

            path.RemoveAt(path.Count - 1);
        }

        private void PushAllLeaves(Node node, object value, List<int> path, int ownerId)
        {
            if (node.IsLeaf)
            {
                if (node.IsNull)
                    return;

                if (NetworkService.CanOriginateSync(ownerId))
                {
                    Type valueType = node.FieldInfo != null ? node.FieldInfo.FieldType : value.GetType();
                    NetworkService.ReplicateValuePacket(path, value, valueType, node.Metadata);
                }
                return;
            }

            foreach (Node child in node.GetChildren())
            {
                object childValue = ResolveNodeValue(child, value);

                path.Add(child.Id);
                PushAllLeaves(child, childValue, path, ownerId);
                path.RemoveAt(path.Count - 1);
            }
        }

        private static FieldInfo FindNetField(Type type, int netId)
        {
            foreach (FieldInfo field in GetAllFields(type))
            {
                NetAttribute netAttribute = field.GetCustomAttribute<NetAttribute>();

                if (netAttribute != null && netAttribute.id == netId)
                    return field;
            }

            return null;
        }

        private static object CreateMissingElement(object collection, int id)
        {
            Type elementType = NetArrayUtility.GetDeclaredElementType(collection);

            if (elementType == null)
                return null;

            if (collection is IDictionary dictionary)
            {
                object key = ConvertKey(dictionary, id);
                object newValue = Activator.CreateInstance(elementType);
                dictionary[key] = newValue;
                return newValue;
            }

            if (NetArrayUtility.IsArrayLike(collection))
            {
                object arrayElement = Activator.CreateInstance(elementType);
                SetElementAt(collection, id, arrayElement);
                return arrayElement;
            }

            IList list = (IList)collection;

            while (list.Count <= id)
            {
                list.Add(Activator.CreateInstance(elementType));
            }

            if (list[id] == null)
            {
                list[id] = Activator.CreateInstance(elementType);
            }

            return list[id];
        }

        private void EnsureCollectionChildren(Node collectionNode, object collection, int upToIndexInclusive)
        {
            if (collection is IDictionary dictionary)
            {
                EnsureDictionaryChild(collectionNode, dictionary, upToIndexInclusive);
                return;
            }

            int existingNodeCount = collectionNode.GetChildCount();

            if (!NetArrayUtility.IsArrayLike(collection) && GetCollectionCount(collection) <= upToIndexInclusive)
            {
                CreateMissingElement(collection, upToIndexInclusive);
            }

            if (existingNodeCount <= upToIndexInclusive)
            {
                HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);

                for (int index = existingNodeCount; index <= upToIndexInclusive; index++)
                {
                    object elementValue = GetElementAt(collection, index);
                    Node elementNode = BuildElementNode(index, elementValue, visited, collectionNode.Metadata);
                    collectionNode.AddChild(elementNode);
                }
            }

            collectionNode.TrackedCount = GetCollectionCount(collection);
        }

        private void EnsureDictionaryChild(Node collectionNode, IDictionary dictionary, int key)
        {
            if (!collectionNode.TryGetChild(key, out Node _))
            {
                object elementValue = GetElementAt(dictionary, key);

                if (elementValue == null)
                {
                    elementValue = CreateMissingElement(dictionary, key);
                }

                HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);
                Node elementNode = BuildElementNode(key, elementValue, visited, collectionNode.Metadata);
                collectionNode.AddChild(elementNode);
            }

            collectionNode.TrackedCount = GetCollectionCount(dictionary);
        }

        private object EnsureChild(ref Node currentNode, object parentInstance, List<int> path, int pathIndex, bool isLeaf)
        {
            int childId = path[pathIndex];

            if (currentNode.IsCollection)
            {
                EnsureCollectionChildren(currentNode, parentInstance, childId);

                currentNode.TryGetChild(childId, out Node collectionChild);
                object elementValue = GetElementAt(parentInstance, childId);

                Type declaredElementType = NetArrayUtility.GetDeclaredElementType(parentInstance);

                if (declaredElementType != null && declaredElementType.IsArray)
                {
                    Array grownElement = NetArrayUtility.EnsureShape(elementValue as Array, declaredElementType, path, pathIndex);

                    if (!ReferenceEquals(grownElement, elementValue))
                    {
                        SetElementAt(parentInstance, childId, grownElement);
                    }

                    elementValue = grownElement;
                }
                else if (elementValue == null && !isLeaf)
                {
                    elementValue = CreateMissingElement(parentInstance, childId);
                }

                if (collectionChild.IsNull && elementValue != null)
                {
                    HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);
                    RebuildNode(collectionChild, elementValue, elementValue.GetType(), visited);
                }

                currentNode = collectionChild;
                return elementValue;
            }

            bool exists = currentNode.TryGetChild(childId, out Node fieldChild);
            FieldInfo field = exists ? fieldChild.FieldInfo : FindNetField(parentInstance.GetType(), childId);
            object childValue = field.GetValue(parentInstance);

            if (field.FieldType.IsArray)
            {
                Array grownField = NetArrayUtility.EnsureShape(childValue as Array, field.FieldType, path, pathIndex);

                if (!ReferenceEquals(grownField, childValue))
                {
                    field.SetValue(parentInstance, grownField);
                }

                childValue = grownField;
            }
            else if (childValue == null && !isLeaf)
            {
                childValue = Activator.CreateInstance(field.FieldType);
                field.SetValue(parentInstance, childValue);
            }

            if (!exists)
            {
                HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);
                fieldChild = BuildFieldNode(childId, field, childValue, visited);
                currentNode.AddChild(fieldChild);
            }
            else if (fieldChild.IsNull && childValue != null)
            {
                HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);
                RebuildNode(fieldChild, childValue, field.FieldType, visited);
            }

            currentNode = fieldChild;
            return childValue;
        }

        private void TravelGraph(in SetValueNodeEvent setValueNodeEvent)
        {
            List<int> path = setValueNodeEvent.path;

            NetBananaConsole.Log("Replicate: Traveling graph");

            if (path == null || path.Count < 2)
            {
                NetBananaConsole.Error("Replicate: received path too short to resolve a leaf");
                return;
            }

            if (!_roots.TryGetValue(path[0], out (Node, object, int) root))
            {
                NetBananaConsole.Error($"Replicate: no root registered for id {path[0]}");
                return;
            }

            int sourceClientId = NetworkService.CurrentlyHandlingPacket.clientId;

            if (!NetworkService.CanApplySync(root.Item3, sourceClientId))
            {
                NetBananaConsole.Error("Replicate: rejected value from unauthorized source");
                return;
            }

            Node currentNode = root.Item1;
            object currentInstance = root.Item2;

            for (int i = 1; i < path.Count - 1; i++)
            {
                currentInstance = EnsureChild(ref currentNode, currentInstance, path, i, false);
            }

            EnsureChild(ref currentNode, currentInstance, path, path.Count - 1, true);

            Node leaf = currentNode;

            NetBananaConsole.Log("Replicate: FOUND AND SETTING REPLICATE VALUE");

            if (leaf.FieldInfo != null)
            {
                object valueToSet = setValueNodeEvent.newValue;
                if (leaf.FieldInfo.FieldType.IsEnum && valueToSet != null)
                {
                    valueToSet = Enum.ToObject(leaf.FieldInfo.FieldType, valueToSet);
                }

                leaf.FieldInfo.SetValue(currentInstance, valueToSet);
                leaf.HashValue = leaf.FieldInfo.GetValue(currentInstance).GetHashCode();
            }
            else
            {
                SetElementAt(currentInstance, leaf.ElementIndex, setValueNodeEvent.newValue);
                leaf.HashValue = GetElementAt(currentInstance, leaf.ElementIndex).GetHashCode();
            }
        }
    }
}
