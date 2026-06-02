using System;
using System.Reflection;
using UnityEngine;

//Array, pila cola lista y diccionario
//Cuentan las listas de listas

internal class EntryPoint : MonoBehaviour
{
    [Net(0)] int a;
    [Net(1)] ClassB b;

    private void Start()
    {
        object currentNode = this;
        Type currentType = GetType();

        Inspect(currentNode, currentType);
    }


    private void Inspect(object currentNode, Type currentType)
    {
        foreach (FieldInfo field in GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            NetAttribute netAttribute = field.GetCustomAttribute<NetAttribute>();

            if (netAttribute != null)
            {
                if (field.FieldType.IsPrimitive || field.FieldType.IsEnum || field.FieldType == typeof(string))
                {
                    Debug.Log(netAttribute.id + " - " + field.Name);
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
    [Net(0)] public ClassC cPrime;
    [Net(1)] public ClassC c;
    [Net(2)] public float j;
    [Net(3)] public double k;
}

class ClassC : ClassCBase
{
    [Net(1)] public int n;
    [Net(2)] public int m;
}

public class ClassCBase
{
    [Net(0)] public float h;
}

public class NetAttribute : Attribute
{
    public int id;
    public NetAttribute(int id)
    {
        this.id = id;
    }
}
