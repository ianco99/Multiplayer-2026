using System.Collections.Generic;
using System.Reflection;

namespace NetBanana.Reflection
{
    public readonly struct Node
    {
        private readonly List<Node> childNodes;
        private readonly FieldInfo access;
        private readonly int id;
        private readonly int hashValue;
        private readonly bool isLeaf;
        private readonly bool isNull;

        //root
        public Node(int id)
        {
            this.id = id;
            this.hashValue = 0;
            childNodes = new List<Node>();
            this.isLeaf = false;
            this.isNull = false;
            this.access = null;
        }

        //branch
        public Node(int id, FieldInfo access)
        {
            this.id = id;
            this.hashValue = 0;
            childNodes = new List<Node>();
            this.isLeaf = false;
            this.isNull = false;
            this.access = access;
        }

        //Leaf
        public Node(int id, int hashValue, FieldInfo access)
        {
            this.id = id;
            this.hashValue = hashValue;
            this.childNodes = new List<Node>();
            this.isLeaf = true;
            this.isNull = false;
            this.access = access;
        }

        //null leaf
        public Node(int id, bool isNull, FieldInfo access)
        {
            this.id = id;
            this.hashValue = 0;
            this.childNodes = new List<Node>();
            this.isLeaf = true;
            this.isNull = true;
            this.access = access;
        }

        public void AddChild(Node childNode)
        {
            childNodes.Add(childNode);
        }

        public void RemoveChild(Node childNode)
        {
            childNodes.Remove(childNode);
        }

        public Node GetChild(int id)
        {
            return childNodes[id];
        }

        public bool IsLeaf => isLeaf || childNodes.Count <= 0;
        public bool IsNull => isNull;
        public int Id => id;
        public FieldInfo FieldInfo => access;
        public int HashValue => hashValue;
        public int GetChildCount() => childNodes.Count;
    }
}
