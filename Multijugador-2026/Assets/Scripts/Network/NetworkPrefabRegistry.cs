using System;
using UnityEngine;

namespace Gameplay
{
    [Serializable]
    public struct NetworkPrefabEntry
    {
        public int typeId;
        public GameObject prefab;
    }

    public class NetworkPrefabRegistry : MonoBehaviour
    {
        [SerializeField] private NetworkPrefabEntry[] entries;

        public bool TryGetPrefab(int typeId, out GameObject prefab)
        {
            foreach (NetworkPrefabEntry entry in entries)
            {
                if (entry.typeId == typeId)
                {
                    prefab = entry.prefab;
                    return true;
                }
            }

            prefab = null;
            return false;
        }
    }
}
