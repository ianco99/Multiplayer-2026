using BaseDLL.Source.BaseDLL.Entity.Events;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
using NetBanana.Logs;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace NetBanana.Reflection
{
    public readonly struct Node
    {
        private readonly int id;
        private readonly List<Node> childNodes;
        private readonly int hashValue;
        private readonly bool isLeaf;
        private readonly bool isNull;

        //root/branch
        public Node(int id)
        {
            this.id = id;
            this.hashValue = 0;
            childNodes = new List<Node>();
            this.isLeaf = false;
            this.isNull = false;
        }

        //Leaf
        public Node(int id, int hashValue)
        {
            this.id = id;
            this.hashValue = hashValue;
            this.childNodes = new List<Node>();
            this.isLeaf = true;
            this.isNull = false;
        }

        //null leaf
        public Node(int id, bool isNull)
        {
            this.id = id;
            this.hashValue = 0;
            this.childNodes = new List<Node>();
            this.isLeaf = true;
            this.isNull = true;
        }

        public void AddChild(Node childNode)
        {
            childNodes.Add(childNode);
        }

        public void RemoveChild(Node childNode)
        {
            childNodes.Remove(childNode);
        }

        public void GetChild(int id)
        {
            childNodes[id] = this;
        }

        public bool IsLeaf => isLeaf || childNodes.Count <= 0;
        public int Id => id;

        public int GetChildCount() => childNodes.Count;
    }

    internal class SnapshotTaker : IService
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
                        newNode = new Node(netAttribute.id, true);
                    }
                    else
                    {
                        if (field.FieldType.IsPrimitive || field.FieldType.IsEnum || field.FieldType == typeof(string))
                        {
                            int hashValue = field.GetValue(currentNode).GetHashCode();

                            newNode = new Node(netAttribute.id, hashValue);
                        }
                        else
                        {

                            if (currentNode != null)
                            {
                                object value = field.GetValue(currentNode);

                                if (value != null)
                                {
                                    newNode = new Node(netAttribute.id);
                                    Inspect(field.GetValue(currentNode), field.FieldType, newNode);
                                }
                                else
                                    newNode = new Node(netAttribute.id, true);
                            }
                            else
                            {
                                newNode = new Node(netAttribute.id, true);
                            }
                        }
                    }


                    parentNode.AddChild(newNode);
                }
            }
        }
    }
}
