using ianco99.ToolBox.Services;
using NetBanana.Logs;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Xml.Linq;

namespace NetBanana.Reflection
{
    public readonly struct Node
    {
        private readonly int id;
        private readonly List<Node> childNodes;

        public Node(int id)
        {
            this.id = id;
            childNodes = new List<Node>();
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

        public int Id => id;

        public int GetChildCount() => childNodes.Count;
    }

    internal class SnapshotTaker : IService
    {
        public bool IsPersistance => true;
        private List<Node> _roots;

        public void TakeSnapshot(object entryPoint, Type entryType)
        {
            Node root = new Node();

            Inspect(entryPoint, entryType, root);

            _roots.Add(root);
            NetBananaConsole.Error(root.ToString());
        }

        private void Inspect(object currentNode, Type currentType, Node parentNode)
        {
            //if(currentNode == null)
            //{
            //Debug.Log($"{currentType} is not an instanced variable!");
            //return;
            //}


            foreach (FieldInfo field in currentType.GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                                                              BindingFlags.Instance))
            {
                NetAttribute netAttribute = field.GetCustomAttribute<NetAttribute>();

                if (netAttribute != null)
                {
                    NetBananaConsole.Log(netAttribute.id + " - " + field.Name);
                    Node newNode = new Node(netAttribute.id);
                    parentNode.AddChild(newNode);

                    if (field.FieldType.IsPrimitive || field.FieldType.IsEnum || field.FieldType == typeof(string))
                    {
                        //End of branch
                        //[LEAVE]
                    }
                    else
                    {
                        if (currentNode != null)
                            Inspect(field.GetValue(currentNode), field.FieldType, newNode);
                    }
                }
            }
        }
    }
}
