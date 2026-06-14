using BaseDLL.Source.BaseDLL.Entity.Events;
using BaseDLL.Source.BaseDLL.Reflection.Events;
using ianco99.ToolBox.DataFlow;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Logs;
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

        public SnapshotTaker()
        {
            EventBus.Subscribe<StartRootEvent>(TakeSnapshot);
            EventBus.Subscribe<SetValueNodeEvent>(TravelGraph);
            NetBananaConsole.Error("ESTA ES LA DATA DONDE ME SUSCRIBO YO");
        }

        public void TakeSnapshot(in StartRootEvent startRootEvent)
        {
            rootIndex++;
            Node root = new Node(rootIndex);

            NetBananaConsole.Error("ESTA ES LA DATA DONDE TIRO SNAPSHOT DE ESTA DATA:");
            NetBananaConsole.Error($"TIPO: {startRootEvent.rootType} OBJETO: {startRootEvent.rootObject} NODO: {root}");

            Inspect(startRootEvent.rootObject, startRootEvent.rootType, root);

            _roots.Add(root.Id, (root, startRootEvent.rootObject));

            EventBus.Raise<DebugRootEvent>(root);

            NetBananaConsole.Error(root.ToString());
        }

        private void Inspect(object currentNode, Type currentType, Node parentNode)
        {
            int sasa = currentType.GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                                                              BindingFlags.Instance).Length;
            NetBananaConsole.Log($"{sasa} VARIABLES");
            Node newNode;

            foreach (FieldInfo field in currentType.GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                                                              BindingFlags.Instance))
            {
                NetAttribute netAttribute = field.GetCustomAttribute<NetAttribute>();

                NetBananaConsole.Log($"IS MY NETWORK ATTRIBUTE BEING FOUND? {netAttribute != null} ");

                if (netAttribute != null)
                {
                    NetBananaConsole.Log(netAttribute.id + " - " + field.Name);

                    if (currentNode == null)
                    {
                        NetBananaConsole.Log($"NODE IS OF NULL VALUE");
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

            foreach (KeyValuePair<int, (Node, object)> root in _roots)
            {
                List<int> path = new List<int>();
                RunNode(root.Value.Item1, root.Value.Item2, path);
            }
        }

        private void RunNode(in Node node, object instance, List<int> path)
        {
            path.Add(node.Id);

            if (!node.IsLeaf)
            {
                for (int i = 0; i < node.GetChildCount(); i++)
                {
                    if (node.GetChild(i).IsLeaf)
                    {
                        RunNode(node.GetChild(i), instance, path);
                    }
                    else
                    {
                        RunNode(node.GetChild(i), node.GetChild(i).FieldInfo.GetValue(instance), path);
                    }
                }
            }
            else
            {
                NetBananaConsole.Error($"Reviewing value({node.HashValue} of leaf: {node.Id} with fieldinfo: {node.FieldInfo.Name} of instance {instance}");

                if (node.IsNull)
                {
                    NetBananaConsole.Error($"node is null");
                }
                else
                {
                    int newValueHash = node.FieldInfo.GetValue(instance).GetHashCode();

                    if (node.HashValue != newValueHash)
                    {
                        NetBananaConsole.Log("HOLY SHIT DID YOU JUST CHANGE SOMETHING??");
                        NetworkService.ReplicateValuePacket(path, node.FieldInfo.GetValue(instance), node.FieldInfo.FieldType);
                    }
                    else
                    {
                        //Nothing changed lol
                    }
                }
            }
        }
        private void ReplicateValue(in SetValueNodeEvent setValueNodeEvent)
        {

        }

        private void TravelGraph(in SetValueNodeEvent setValueNodeEvent)
        {
            int index = 0;

            SearchNode(_roots[setValueNodeEvent.path[0]], setValueNodeEvent.path, ref index, setValueNodeEvent.newValue);
        }

        private void SearchNode((Node, object) node, List<int> path, ref int index, object newValue)
        {

            if (index == path.Count)//found leaf
            {
                //Set value
                node.Item1.GetChild(path[index]).FieldInfo.SetValue(node.Item2, newValue);
                node.Item1.HashValue = node.Item1.GetChild(path[index]).FieldInfo.GetValue(node.Item2).GetHashCode();

                NetworkService.ReplicateValuePacket(path, node.Item1.GetChild(path[index]).FieldInfo.GetValue(node.Item2), node.Item1.GetChild(path[index]).FieldInfo.GetValue(node.Item2).GetType());
            }
            else
            {
                index++;
                SearchNode((node.Item1.GetChild(path[index]),
                            node.Item1.GetChild(path[index]).FieldInfo.GetValue(node.Item2)), path, ref index, newValue);
            }
        }
    }
}
