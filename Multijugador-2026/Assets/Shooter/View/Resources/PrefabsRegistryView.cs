using System.Collections.Generic;
using ianco99.ToolBox.Blueprints;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Shooter.View.Data;
using UnityEngine;

namespace Shooter.View.Resources
{
    public sealed class PrefabsRegistryView : IService
    {
        public const string BASE_MATERIAL_RESOURCE_PATH = "Materials/Base";

        public bool IsPersistance => false;

        private BlueprintRegistry BlueprintRegistry => ServiceProvider.Instance.GetService<BlueprintRegistry>();
        private BlueprintBinder BlueprintBinder => ServiceProvider.Instance.GetService<BlueprintBinder>();

        private readonly Dictionary<int, string> prefabPathByTypeID;
        private readonly Dictionary<int, GameObject> prefabByTypeID;
        private readonly Dictionary<string, BlockKindData> blockKindByID;
        private readonly Dictionary<string, Material> materialByBlockKind;
        private readonly Dictionary<int, WeaponViewData> weaponViewByIndex;
        private Material baseMaterial;

        public PrefabsRegistryView()
        {
            prefabPathByTypeID = new Dictionary<int, string>();
            prefabByTypeID = new Dictionary<int, GameObject>();
            blockKindByID = new Dictionary<string, BlockKindData>();
            materialByBlockKind = new Dictionary<string, Material>();
            weaponViewByIndex = new Dictionary<int, WeaponViewData>();
        }

        public void Init()
        {
            baseMaterial = UnityEngine.Resources.Load<Material>(BASE_MATERIAL_RESOURCE_PATH);

            if (baseMaterial == null)
                throw new MissingReferenceException($"Missing Resources/{BASE_MATERIAL_RESOURCE_PATH}; run Shooter/Build Prefabs");

            List<string> prefabIDs = BlueprintRegistry.BlueprintsOf(TableNamesView.NETWORK_PREFABS_TABLE_NAME);

            for (int i = 0; i < prefabIDs.Count; i++)
            {
                NetworkPrefabData prefabData = (NetworkPrefabData)Bind(new NetworkPrefabData(), TableNamesView.NETWORK_PREFABS_TABLE_NAME, prefabIDs[i]);
                prefabPathByTypeID[prefabData.typeID] = prefabData.prefabResourcePath;
            }

            List<string> blockKindIDs = BlueprintRegistry.BlueprintsOf(TableNamesView.BLOCK_KINDS_TABLE_NAME);

            for (int i = 0; i < blockKindIDs.Count; i++)
            {
                blockKindByID[blockKindIDs[i]] = (BlockKindData)Bind(new BlockKindData(), TableNamesView.BLOCK_KINDS_TABLE_NAME, blockKindIDs[i]);
            }

            List<string> weaponViewIDs = BlueprintRegistry.BlueprintsOf(TableNamesView.WEAPON_VIEWS_TABLE_NAME);

            for (int i = 0; i < weaponViewIDs.Count; i++)
            {
                WeaponViewData weaponView = (WeaponViewData)Bind(new WeaponViewData(), TableNamesView.WEAPON_VIEWS_TABLE_NAME, weaponViewIDs[i]);
                weaponViewByIndex[weaponView.index] = weaponView;
            }
        }

        public bool TryGetPrefab(int typeID, out GameObject prefab)
        {
            if (prefabByTypeID.TryGetValue(typeID, out prefab))
                return prefab != null;

            if (!prefabPathByTypeID.TryGetValue(typeID, out string prefabPath) || string.IsNullOrEmpty(prefabPath))
            {
                prefabByTypeID.Add(typeID, null);
                return false;
            }

            prefab = UnityEngine.Resources.Load<GameObject>(prefabPath);

            if (prefab == null)
                NetBananaConsole.Warning($"Missing prefab Resources/{prefabPath} for network type {typeID}; run Shooter/Build Prefabs");

            prefabByTypeID.Add(typeID, prefab);
            return prefab != null;
        }

        public bool TryGetBlockKind(string kind, out BlockKindData blockKind) => blockKindByID.TryGetValue(kind, out blockKind);

        public Material MaterialOfBlockKind(string kind)
        {
            if (materialByBlockKind.TryGetValue(kind, out Material material))
                return material;

            material = new Material(baseMaterial);

            if (blockKindByID.TryGetValue(kind, out BlockKindData blockKind))
                material.color = new Color(blockKind.colorRed, blockKind.colorGreen, blockKind.colorBlue);

            materialByBlockKind.Add(kind, material);
            return material;
        }

        public Material CreateColoredMaterial(Color color)
        {
            Material material = new Material(baseMaterial);
            material.color = color;
            return material;
        }

        public bool TryGetWeaponView(int weaponIndex, out WeaponViewData weaponView) => weaponViewByIndex.TryGetValue(weaponIndex, out weaponView);

        private object Bind(object data, string tableName, string rowID)
        {
            BlueprintBinder.Apply(ref data, tableName, rowID);
            return data;
        }
    }
}
