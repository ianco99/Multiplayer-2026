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
    private int id;
    private List<Node> childNodes;

    public void AddChild(Node childNode)
    {

    }
}

internal class EntryPoint : MonoBehaviour
{
    [Net(0)] int a;
    [Net(1)] ClassB b = new();


    private void Start()
    {
        object currentNode = this;
        Type currentType = GetType();

        Inspect(currentNode, currentType);
    }


    private void Inspect(object currentNode, Type currentType)
    {
        //if(currentNode == null)
        //{
        //Debug.Log($"{currentType} is not an instanced variable!");
        //return;
        //}

        ConcurrentPool

        foreach (FieldInfo field in currentType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            NetAttribute netAttribute = field.GetCustomAttribute<NetAttribute>();

            if (netAttribute != null)
            {
                Debug.Log(netAttribute.id + " - " + field.Name);

                if (field.FieldType.IsPrimitive || field.FieldType.IsEnum || field.FieldType == typeof(string))
                {
                    //End of branch
                }
                else
                {
                    Inspect(field.GetValue(currentNode), field.FieldType);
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
    [Net(1)] public Node data = new();
}

public class NetAttribute : Attribute
{
    public int id;
    public NetAttribute(int id)
    {
        this.id = id;
    }
}
