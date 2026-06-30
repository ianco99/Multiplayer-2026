using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DictionaryGUIDrawer
{
    private static HashSet<int> expandedStates = new HashSet<int>();

    public static void Draw(IDictionary dictionary)
    {
        if (dictionary == null) return;

        GUILayout.BeginVertical(GUI.skin.box);
        DrawCollection("Raíz del Diccionario", dictionary, 0);
        GUILayout.EndVertical();
    }

    private static void DrawCollection(string label, object obj, int depth)
    {
        if (obj == null)
        {
            GUILayout.Label($"{label}: null");
            return;
        }

        int hash = obj.GetHashCode() ^ depth;
        bool isExpanded = expandedStates.Contains(hash);

        GUILayout.BeginHorizontal();
        GUILayout.Space(depth * 15);
        if (GUILayout.Button(isExpanded ? "-" : "+", GUILayout.Width(25)))
        {
            if (isExpanded) expandedStates.Remove(hash);
            else expandedStates.Add(hash);
        }
        GUILayout.Label(label, GUILayout.ExpandWidth(true));
        GUILayout.EndHorizontal();

        if (isExpanded)
        {
            GUILayout.BeginVertical();
            if (obj is IDictionary dict)
            {
                foreach (DictionaryEntry entry in dict)
                {
                    DrawItem(entry.Key, entry.Value, depth + 1);
                }
            }
            else if (obj is IEnumerable enumerable && !(obj is string))
            {
                int index = 0;
                foreach (var item in enumerable)
                {
                    DrawItem(index, item, depth + 1);
                    index++;
                }
            }
            GUILayout.EndVertical();
        }
    }

    private static void DrawItem(object key, object value, int depth)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Space(depth * 15);

        bool isValueCollection = value != null && value is IEnumerable && !(value is string);
        bool isKeyCollection = key != null && key is IEnumerable && !(key is string);

        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.BeginHorizontal();

        GUILayout.BeginVertical(GUILayout.Width(150));
        if (isKeyCollection)
        {
            DrawCollection("Llave (Colección)", key, depth);
        }
        else
        {
            GUILayout.Label(key != null ? key.ToString() : "null");
        }
        GUILayout.EndVertical();

        GUILayout.BeginVertical();
        if (isValueCollection)
        {
            DrawCollection("Valor (Colección)", value, depth);
        }
        else
        {
            GUILayout.Label(value != null ? value.ToString() : "null");
        }
        GUILayout.EndVertical();

        GUILayout.EndHorizontal();
        GUILayout.EndVertical();

        GUILayout.EndHorizontal();
    }
}