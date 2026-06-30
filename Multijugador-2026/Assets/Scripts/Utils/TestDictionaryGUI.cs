using System.Collections.Generic;
using UnityEngine;

public class TestDictionaryGUI : MonoBehaviour
{
    public CarController carController;

    private void Start()
    {
        if (carController != null && carController.synchroDictionary == null)
        {
            carController.synchroDictionary = new Dictionary<int, List<SynchroClass>>();
        }
    }

    private void OnGUI()
    {
        if (carController == null)
        {
            GUILayout.Box("ERROR: CarController no esta asignado.");
            return;
        }

        if (carController.synchroDictionary == null)
        {
            GUILayout.Box("ERROR: synchroDictionary es null en CarController.");
            return;
        }

        if (carController.synchroDictionary.Count == 0)
        {
            GUILayout.Box("El diccionario esta vacio. No hay datos para mostrar.");
            return;
        }

        DictionaryGUIDrawer.Draw(carController.synchroDictionary);
    }
}