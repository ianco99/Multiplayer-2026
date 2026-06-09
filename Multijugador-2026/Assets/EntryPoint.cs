using ianco99.ToolBox.Pool;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

//Array, pila cola lista y diccionario
//Cuentan las listas de listas

public class Node
{
    private Node parent;
    private int id;
    private List<Node> childNodes;

    public Node(int id)
    {
        //root
        id = id;
        parent = this;
        childNodes = new List<Node>();
    }

    public Node(Node parent, int id)
    {
        this.parent = parent;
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

    public int GetChildCount() => childNodes.Count;
}

internal class EntryPoint : MonoBehaviour
{
    [Net(0)] int a;
    [Net(1)] ClassB b = new();


    private void Start()
    {
        object currentNode = this;
        Type currentType = GetType();


        Node root = new Node(-1);

        Inspect(currentNode, currentType, root);

        Debug.Log(root.ToString());
    }


    private void Inspect(object currentNode, Type currentType, Node parentNode)
    {
        //if(currentNode == null)
        //{
        //Debug.Log($"{currentType} is not an instanced variable!");
        //return;
        //}


        foreach (FieldInfo field in currentType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            NetAttribute netAttribute = field.GetCustomAttribute<NetAttribute>();

            if (netAttribute != null)
            {
                Debug.Log(netAttribute.id + " - " + field.Name);
                Node newNode = new Node(parentNode, netAttribute.id);
                parentNode.AddChild(newNode);

                if (field.FieldType.IsPrimitive || field.FieldType.IsEnum || field.FieldType == typeof(string))
                {
                    //End of branch
                    //[LEAVE]
                }
                else
                {
                    Inspect(field.GetValue(currentNode), field.FieldType, newNode);
                }
            }
        }
    }
}


//empezas desde arriba, bajas en herencias hasta object, y empezas a leer
class ClassB
{
    [Net(0)] public ClassC cPrime = new();
    [Net(1)] public ClassC c = new();
    [Net(2)] public float j;
    [Net(3)] public double k;
}

class ClassC : ClassCBase
{
    [Net(2)] public int n = new();
    [Net(3)] public int m = new();
}

public class ClassCBase
{
    [Net(0)] public float h;
    [Net(1)] public Node data = new(-2);
}

public class NetAttribute : Attribute
{
    public int id;
    public NetAttribute(int id)
    {
        this.id = id;
    }
}
