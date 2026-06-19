using BaseDLL.Source.BaseDLL.Entity.Events;
using ianco99.ToolBox.DataFlow;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Logs;
using NetBanana.Reflection.Events;
using System;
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

            Inspect(startRootEvent.rootObject, startRootEvent.rootType, root);

            _roots.Add(root.Id, (root, startRootEvent.rootObject));

            EventBus.Raise<DebugRootEvent>(root);

            NetBananaConsole.Error(root.ToString());
        }

        private void Inspect(object currentNode, Type currentType, Node parentNode)
        {
            int sasa = currentType.GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                                                              BindingFlags.Instance).Length;
            //NetBananaConsole.Log($"{sasa} VARIABLES");
            Node newNode;

            foreach (FieldInfo field in currentType.GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                                                              BindingFlags.Instance))
            {
                NetAttribute netAttribute = field.GetCustomAttribute<NetAttribute>();

                // NetBananaConsole.Log($"IS MY NETWORK ATTRIBUTE BEING FOUND? {netAttribute != null} ");

                if (netAttribute != null)
                {
                    // NetBananaConsole.Log(netAttribute.id + " - " + field.Name);

                    if (currentNode == null)
                    {
                        //  NetBananaConsole.Log($"NODE IS OF NULL VALUE");
                        newNode = new Node(netAttribute.id, true, field);
                    }
                    else
                    {
                        if (field.FieldType.IsPrimitive || field.FieldType.IsEnum || field.FieldType == typeof(string))
                        {
                            int hashValue = field.GetValue(currentNode).GetHashCode();

                            newNode = new Node(netAttribute.id, hashValue, field);
                        }
                        else
                        {

                            if (currentNode != null)
                            {
                                object value = field.GetValue(currentNode);

                                if (value != null)
                                {
                                    newNode = new Node(netAttribute.id, field);

                                    Inspect(field.GetValue(currentNode), field.FieldType, newNode);
                                }
                                else
                                    newNode = new Node(netAttribute.id, true, field);
                            }
                            else
                            {
                                newNode = new Node(netAttribute.id, true, field);
                            }
                        }
                    }

                    parentNode.AddChild(newNode);
                }
            }
        }

        public void Tick(float deltaTime)
        {
            elapsed += deltaTime;

            if(elapsed >= 0)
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
            else
            {
                //NetBananaConsole.Error($"Reviewing value({node.HashValue} of leaf: {node.Id} with fieldinfo: {node.FieldInfo.Name} of instance {instance}");

                if (node.IsNull)
                {
                    //NetBananaConsole.Error($"node is null");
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
