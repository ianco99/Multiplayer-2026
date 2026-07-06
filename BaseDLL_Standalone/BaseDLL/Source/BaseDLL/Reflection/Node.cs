using NetBanana.Packets;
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
        private bool isLeaf;
        private bool isNull;
        private bool isCollection;
        private int trackedCount;
        private readonly bool isElement;
        private readonly int elementIndex;

        //root
        public Node(int id)
        {
            this.id = id;
            childNodes = new Dictionary<int, Node>();
            this.access = null;
        }

        //branch
        public Node(int id, FieldInfo access)
        {
            this.id = id;
            childNodes = new Dictionary<int, Node>();
            this.access = access;
        }

        //Leaf
        public Node(int id, int hashValue, FieldInfo access)
        {
            this.id = id;
            childNodes = new Dictionary<int, Node>();
            this.access = access;
            SetLeaf(hashValue);
        }

        //null leaf
        public Node(int id, bool isNull, FieldInfo access)
        {
            this.id = id;
            childNodes = new Dictionary<int, Node>();
            this.access = access;
            MarkNull();
        }

        private Node(int index, bool isElement)
        {
            this.id = index;
            this.elementIndex = index;
            this.isElement = isElement;
            childNodes = new Dictionary<int, Node>();
            this.access = null;
        }

        public static Node CreateElement(int index)
        {
            return new Node(index, true);
        }

        public void AddChild(Node childNode)
        {
            childNodes.Add(childNode.id, childNode);
        }

        public void RemoveChild(Node childNode)
        {
            childNodes.Remove(childNode.id);
        }

        public void RemoveChild(int id)
        {
            childNodes.Remove(id);
        }

        public Node GetChild(int id)
        {
            return childNodes[id];
        }

        public bool TryGetChild(int id, out Node child)
        {
            return childNodes.TryGetValue(id, out child);
        }

        public Dictionary<int, Node>.ValueCollection GetChildren()
        {
            return childNodes.Values;
        }

        public void ClearChildren()
        {
            childNodes.Clear();
        }

        public void MarkNull()
        {
            isNull = true;
            isLeaf = true;
            isCollection = false;
            hashValue = 0;
            trackedCount = 0;
            ClearChildren();
        }

        public void SetLeaf(int hash)
        {
            isNull = false;
            isLeaf = true;
            isCollection = false;
            hashValue = hash;
            trackedCount = 0;
            ClearChildren();
        }

        public void SetBranch()
        {
            isNull = false;
            isLeaf = false;
            isCollection = false;
            hashValue = 0;
            trackedCount = 0;
            ClearChildren();
        }

        public void SetCollection(int count)
        {
            isNull = false;
            isLeaf = false;
            isCollection = true;
            hashValue = 0;
            trackedCount = count;
            ClearChildren();
        }

        public bool IsLeaf => isLeaf;
        public bool HasChilds => childNodes.Count > 0;
        public bool IsNull => isNull;
        public bool IsCollection => isCollection;
        public bool IsElement => isElement;
        public bool IsRoot => access == null && !isElement;
        public int ElementIndex => elementIndex;
        public int Id => id;
        public FieldInfo FieldInfo => access;
        public int HashValue { get => hashValue; set { hashValue = value; } }
        public int TrackedCount { get => trackedCount; set { trackedCount = value; } }
        public PacketMetadata Metadata { get; set; } = PacketMetadata.Important;
        public int GetChildCount() => childNodes.Count;
    }
}
