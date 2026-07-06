using BaseDLL.Source.BaseDLL.Entity.Events;
using ianco99.ToolBox.DataFlow;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Logs;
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
        private Dictionary<int, (Node, object)> _roots = new Dictionary<int, (Node, object)>();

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

            _roots.Add(root.Id, (root, startRootEvent.rootObject));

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
            if (IsPrimitiveLike(field.FieldType))
            {
                return value == null
                    ? new Node(id, true, field)
                    : new Node(id, value.GetHashCode(), field);
            }

            if (value == null)
                return new Node(id, true, field);

            if (!field.FieldType.IsValueType && (IsRegisteredRoot(value) || !visited.Add(value)))
                return new Node(id, true, field);

            if (IsCollectionType(field.FieldType))
            {
                Node collectionNode = new Node(id, field);
                collectionNode.SetCollection(GetCollectionCount(value));
                InspectCollection(collectionNode, value, visited);
                return collectionNode;
            }

            Node branchNode = new Node(id, field);
            Inspect(value, field.FieldType, branchNode, visited);
            return branchNode;
        }

        private void InspectCollection(Node collectionNode, object collection, HashSet<object> visited)
        {
            int index = 0;

            if (collection is IDictionary dictionary)
            {
                IDictionaryEnumerator enumerator = dictionary.GetEnumerator();

                while (enumerator.MoveNext())
                {
                    Node elementNode = BuildElementNode(index, enumerator.Value, visited);
                    collectionNode.AddChild(elementNode);
                    index++;
                }

                return;
            }

            foreach (object item in (IEnumerable)collection)
            {
                Node elementNode = BuildElementNode(index, item, visited);
                collectionNode.AddChild(elementNode);
                index++;
            }
        }

        private Node BuildElementNode(int index, object elementValue, HashSet<object> visited)
        {
            Node node = Node.CreateElement(index);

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
                InspectCollection(node, elementValue, visited);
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
                InspectCollection(node, value, visited);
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
            return ((ICollection)value).Count;
        }

        private static object GetElementAt(object collection, int index)
        {
            if (collection is IDictionary dictionary)
            {
                IDictionaryEnumerator enumerator = dictionary.GetEnumerator();
                int current = 0;

                while (enumerator.MoveNext())
                {
                    if (current == index)
                        return enumerator.Value;

                    current++;
                }

                return null;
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
            if (collection is IList list)
            {
                list[index] = newValue;
                return;
            }

            if (collection is IDictionary dictionary)
            {
                IDictionaryEnumerator enumerator = dictionary.GetEnumerator();
                int current = 0;

                while (enumerator.MoveNext())
                {
                    if (current == index)
                    {
                        dictionary[enumerator.Key] = newValue;
                        return;
                    }

                    current++;
                }
            }
        }

        private static object ResolveNodeValue(Node node, object incomingInstance)
        {
            if (node.IsRoot)
                return incomingInstance;

            if (node.IsElement)
                return GetElementAt(incomingInstance, node.ElementIndex);

            return node.FieldInfo.GetValue(incomingInstance);
        }

        private void ReconcileCollection(Node collectionNode, object collection, int newCount)
        {
            int oldCount = collectionNode.TrackedCount;

            if (newCount > oldCount)
            {
                HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);

                for (int index = oldCount; index < newCount; index++)
                {
                    object elementValue = GetElementAt(collection, index);
                    Node elementNode = BuildElementNode(index, elementValue, visited);
                    collectionNode.AddChild(elementNode);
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

        private static List<FieldInfo> GetAllFields(Type type)
        {
            List<FieldInfo> fields = new List<FieldInfo>();

            Type current = type;
            while (current != null && current != typeof(object))
            {
                FieldInfo[] declared = current.GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                                                         BindingFlags.Instance | BindingFlags.DeclaredOnly);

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
            foreach (KeyValuePair<int, (Node, object)> root in _roots)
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

            foreach (KeyValuePair<int, (Node, object)> root in _roots)
            {
                if (ReferenceEquals(root.Value.Item2, target))
                {
                    path.Add(root.Key);
                    return true;
                }
            }

            foreach (KeyValuePair<int, (Node, object)> root in _roots)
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

        public object ResolveInstancePath(List<int> path)
        {
            if (path == null || path.Count == 0)
                return null;

            if (!_roots.TryGetValue(path[0], out (Node, object) root))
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

                foreach (KeyValuePair<int, (Node, object)> root in _roots)
                {
                    List<int> path = new List<int>();
                    RunNode(root.Value.Item1, root.Value.Item2, path);
                }
            }

        }

        private void RunNode(Node node, object incomingInstance, List<int> path)
        {
            path.Add(node.Id);

            object value = ResolveNodeValue(node, incomingInstance);

            if (node.IsRoot)
            {
                foreach (Node child in node.GetChildren())
                {
                    RunNode(child, value, path);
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

                if (node.IsLeaf)
                {
                    NetworkService.ReplicateValuePacket(path, value, declaredType);
                }
            }
            else if (value == null && node.IsNull)
            {
            }
            else if (node.IsCollection)
            {
                int count = GetCollectionCount(value);

                if (count != node.TrackedCount)
                {
                    ReconcileCollection(node, value, count);
                    node.TrackedCount = count;
                }

                foreach (Node child in node.GetChildren())
                {
                    RunNode(child, value, path);
                }
            }
            else if (node.IsLeaf)
            {
                int newValueHash = value.GetHashCode();

                if (node.HashValue != newValueHash)
                {
                    node.HashValue = newValueHash;

                    Type valueType = node.FieldInfo != null ? node.FieldInfo.FieldType : value.GetType();
                    NetworkService.ReplicateValuePacket(path, value, valueType);
                }
            }
            else
            {
                foreach (Node child in node.GetChildren())
                {
                    RunNode(child, value, path);
                }
            }

            path.RemoveAt(path.Count - 1);
        }

        private void TravelGraph(in SetValueNodeEvent setValueNodeEvent)
        {
            NetBananaConsole.Log("Replicate: Traveling graph");

            List<int> path = setValueNodeEvent.path;

            if (path == null || path.Count < 2)
            {
                NetBananaConsole.Error("Replicate: received path too short to resolve a leaf");
                return;
            }

            if (!_roots.TryGetValue(path[0], out (Node, object) root))
            {
                NetBananaConsole.Error($"Replicate: no root registered for id {path[0]}");
                return;
            }

            Node currentNode = root.Item1;
            object currentInstance = root.Item2;

            for (int i = 1; i < path.Count - 1; i++)
            {
                currentNode = currentNode.GetChild(path[i]);
                currentInstance = ResolveNodeValue(currentNode, currentInstance);
            }

            Node leaf = currentNode.GetChild(path[path.Count - 1]);

            NetBananaConsole.Log("Replicate: FOUND AND SETTING REPLICATE VALUE");

            if (leaf.FieldInfo != null)
            {
                leaf.FieldInfo.SetValue(currentInstance, setValueNodeEvent.newValue);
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
