using BaseDLL.Source.BaseDLL.Entity.Events;
using ianco99.ToolBox.DataFlow;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
using NetBanana.Logs;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;

namespace NetBanana.Reflection
{

    internal class SnapshotTaker : IService, ITickable
    {
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public bool IsPersistance => true;
        private Dictionary<Node, object> _roots = new Dictionary<Node, object>();

        public SnapshotTaker()
        {
            EventBus.Subscribe<StartRootEvent>(TakeSnapshot);
            NetBananaConsole.Error("ESTA ES LA DATA DONDE ME SUSCRIBO YO");
        }

        public void TakeSnapshot(in StartRootEvent startRootEvent)
        {

            Node root = new Node(-1);

            NetBananaConsole.Error("ESTA ES LA DATA DONDE TIRO SNAPSHOT DE ESTA DATA:");
            NetBananaConsole.Error($"TIPO: {startRootEvent.rootType} OBJETO: {startRootEvent.rootObject} NODO: {root}");

            Inspect(startRootEvent.rootObject, startRootEvent.rootType, root);

            _roots.Add(root, startRootEvent.rootObject);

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
            foreach (KeyValuePair<Node, object> root in _roots)
            {
                RunNode(root.Key, root.Value);
            }
        }

        private void RunNode(in Node node, object instance)
        {
            if (!node.IsLeaf)
            {
                for (int i = 0; i < node.GetChildCount(); i++)
                {
                    if (node.GetChild(i).IsLeaf)
                    {
                        RunNode(node.GetChild(i), instance);
                    }
                    else
                    {
                        RunNode(node.GetChild(i), node.GetChild(i).FieldInfo.GetValue(instance));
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
                        //node = new Node(node.Id, node.FieldInfo.GetValue(instance).GetHashCode(), node.FieldInfo);
                        //TODO: save as "in" parameter of method a List of integers to know how to reach this node again. Do it and replace node with another.
                    }
                    else
                    {
                    
                    }
                }
            }
        }
    }
}
