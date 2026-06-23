using System.Collections.Generic;
using System.Reflection;

namespace NetBanana.Reflection
{
    public class Node
    {
        private readonly Dictionary<int, Node> childNodes;
        private readonly FieldInfo access;
        private readonly int id;
        private int hashValue;
        private readonly bool isLeaf;
        private readonly bool isNull;

        //root
        public Node(int id)
        {
            this.id = id;
            this.hashValue = 0;
            childNodes = new Dictionary<int, Node>();
            this.isLeaf = false;
            this.isNull = false;
            this.access = null;
        }

        //branch
        public Node(int id, FieldInfo access)
        {
            this.id = id;
            this.hashValue = 0;
            childNodes = new Dictionary<int, Node>();
            this.isLeaf = false;
            this.isNull = false;
            this.access = access;
        }

        //Leaf
        public Node(int id, int hashValue, FieldInfo access)
        {
            this.id = id;
            this.hashValue = hashValue;
            this.childNodes = new Dictionary<int, Node>();
            this.isLeaf = true;
            this.isNull = false;
            this.access = access;
        }


        //null leaf
        public Node(int id, bool isNull, FieldInfo access)
        {
            this.id = id;
            this.hashValue = 0;
            this.childNodes = new Dictionary<int, Node>();
            this.isLeaf = true;
            this.isNull = true;
            this.access = access;
        }

        public void AddChild(Node childNode)
        {
            childNodes.Add(childNode.id, childNode);
        }

        public void RemoveChild(Node childNode)
        {
            childNodes.Remove(childNode.id);
        }

        public Node GetChild(int id)
        {
            return childNodes[id];
        }

        public Dictionary<int, Node>.ValueCollection GetChildren()
        {
            return childNodes.Values;
        }

        public bool IsLeaf => isLeaf;
        public bool HasChilds => childNodes.Count > 0;
        public bool IsNull => isNull;
        public int Id => id;
        public FieldInfo FieldInfo => access;
        public int HashValue { get => hashValue; set { hashValue = value; } }
        public int GetChildCount() => childNodes.Count; 
    }
}
