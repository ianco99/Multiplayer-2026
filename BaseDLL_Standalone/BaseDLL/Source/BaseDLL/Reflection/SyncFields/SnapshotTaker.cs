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
            //NetBananaConsole.Error("ESTA ES LA DATA DONDE ME SUSCRIBO YO");
        }

        public void TakeSnapshot(in StartRootEvent startRootEvent)
        {
            rootIndex++;
            Node root = new Node(rootIndex);

            //NetBananaConsole.Error($"TIPO: {startRootEvent.rootType} OBJETO: {startRootEvent.rootObject} NODO: {root}");

            HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);
            visited.Add(startRootEvent.rootObject);

            Inspect(startRootEvent.rootObject, startRootEvent.rootType, root, visited);

            _roots.Add(root.Id, (root, startRootEvent.rootObject));

            EventBus.Raise<DebugRootEvent>(root);

            NetBananaConsole.Error(root.ToString());
        }

        private void Inspect(object currentNode, Type currentType, Node parentNode, HashSet<object> visited)
        {
            foreach (FieldInfo field in GetAllFields(currentType))
            {
                NetAttribute netAttribute = field.GetCustomAttribute<NetAttribute>();

                if (netAttribute == null)
                    continue;

                Node newNode;

                if (currentNode == null)
                {
                    newNode = new Node(netAttribute.id, true, field);
                }
                else if ((field.FieldType.IsPrimitive || field.FieldType.IsEnum || field.FieldType == typeof(string)) && field.FieldType != typeof(Array))
                {
                    int hashValue = field.GetValue(currentNode).GetHashCode();
                    newNode = new Node(netAttribute.id, hashValue, field);
                }
                else
                {
                    bool inheritsCollection = false;

                    foreach (var item in field.FieldType.GetInterfaces())
                    {
                        inheritsCollection = item == typeof(ICollection);

                        if (inheritsCollection)
                            break;
                    }

                    object value = field.GetValue(currentNode);

                    if (value == null)
                    {
                        NetBananaConsole.Error($"Found a null node in {field.Name}");
                        newNode = new Node(netAttribute.id, true, field);
                    }
                    else if (!field.FieldType.IsValueType && (IsRegisteredRoot(value) || !visited.Add(value)))
                    {
                        NetBananaConsole.Error($"Found a null node reference type in {field.Name}");
                        newNode = new Node(netAttribute.id, true, field);
                    }
                    else if (inheritsCollection)
                    {
                        int hashValue = field.GetValue(currentNode).GetHashCode();
                        NetBananaConsole.Error($"Found a collection in {field.Name}");
                        newNode = new Node(netAttribute.id, hashValue, field);

                        foreach (var item in (value as ICollection))
                        {
                            NetBananaConsole.Error($"Inspecting child of collection {field.Name}");
                            Inspect(item, field.FieldType, newNode, visited);
                        }
                    }
                    else
                    {
                        newNode = new Node(netAttribute.id, field);
                        Inspect(value, field.FieldType, newNode, visited);
                    }
                }

                parentNode.AddChild(newNode);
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

        private void RunNode(Node node, object instance, List<int> path)
        {
            path.Add(node.Id);

            if (!node.IsLeaf)
            {
                foreach (Node child in node.GetChildren())
                {
                    if (child.IsLeaf)
                    {
                        RunNode(child, instance, path);
                    }
                    else
                    {
                        RunNode(child, child.FieldInfo.GetValue(instance), path);
                    }
                }
            }
            else if (node.IsLeaf && node.HasChilds)    //Collection
            {
                if(node.IsNull)
                {
                    object newValue = node.FieldInfo.GetValue(instance);

                    if(newValue != null)
                    {
                        NetBananaConsole.Error($"FLAG: Node: {node.Id} is NOT null");
                        HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);
                        visited.Add(newValue);

                        Inspect(newValue, node.FieldInfo.FieldType, node, visited);
                    }
                    else
                    {
                        //NetBananaConsole.Error($"Node: {node.Id} is null");
                    }
                }
                else
                {
                    int newValueHash = node.FieldInfo.GetValue(instance).GetHashCode();

                    if (node.HashValue != newValueHash)
                    {
                        //NetBananaConsole.Log("HOLY SHIT DID YOU JUST CHANGE SOMETHING??");

                        object changedValue = node.FieldInfo.GetValue(instance);
                        node.HashValue = newValueHash;

                        NetworkService.ReplicateValuePacket(path, changedValue, node.FieldInfo.FieldType);
                    }
                    else
                    {
                        //Nothing changed lol
                    }
                }
            }
            else
            {
                //NetBananaConsole.Error($"Reviewing value({node.HashValue} of leaf: {node.Id} with fieldinfo: {node.FieldInfo.Name} of instance {instance}");

                if (node.IsNull)
                {
                    object newValue = node.FieldInfo.GetValue(instance);

                    if (newValue != null)
                    {

                        NetBananaConsole.Error($"FLAG01: Node: {node.Id} of type {node.FieldInfo.FieldType} is NOT null");
                        HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);
                        visited.Add(newValue);

                        Inspect(newValue, node.FieldInfo.FieldType, node, visited);
                    }
                    else
                    {
                        //NetBananaConsole.Error($"Node: {node.Id} is null");
                    }
                }
                else
                {
                    int newValueHash = node.FieldInfo.GetValue(instance).GetHashCode();

                    if (node.HashValue != newValueHash)
                    {
                        //NetBananaConsole.Log("HOLY SHIT DID YOU JUST CHANGE SOMETHING??");

                        object changedValue = node.FieldInfo.GetValue(instance);
                        node.HashValue = newValueHash;

                        NetworkService.ReplicateValuePacket(path, changedValue, node.FieldInfo.FieldType);
                    }
                    else
                    {
                        //Nothing changed lol
                    }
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
                currentInstance = currentNode.FieldInfo.GetValue(currentInstance);
            }

            Node leaf = currentNode.GetChild(path[path.Count - 1]);

            NetBananaConsole.Log("Replicate: FOUND AND SETTING REPLICATE VALUE");

            leaf.FieldInfo.SetValue(currentInstance, setValueNodeEvent.newValue);
            leaf.HashValue = leaf.FieldInfo.GetValue(currentInstance).GetHashCode();
        }
    }
}
