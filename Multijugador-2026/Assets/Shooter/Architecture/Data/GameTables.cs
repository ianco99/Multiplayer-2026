using System.Collections.Generic;
using ianco99.ToolBox.Blueprints;
using ianco99.ToolBox.Services;

namespace Shooter.Architecture.Data
{
    public sealed class GameTables : IService
    {
        public bool IsPersistance => false;

        private BlueprintRegistry BlueprintRegistry => ServiceProvider.Instance.GetService<BlueprintRegistry>();
        private BlueprintBinder BlueprintBinder => ServiceProvider.Instance.GetService<BlueprintBinder>();

        private readonly List<WeaponData> weapons;
        private readonly Dictionary<string, MapData> mapByID;
        private readonly Dictionary<string, List<ArenaBlockData>> blocksByMap;
        private readonly Dictionary<string, List<ArenaBlockData>> spawnPointsByMap;
        private readonly List<ArenaBlockData> noBlocks;
        private PlayerData playerData;
        private PowerUpData powerUpData;
        private ClientConfigData clientConfig;

        public PlayerData Player => playerData;
        public PowerUpData PowerUp => powerUpData;
        public ClientConfigData ClientConfig => clientConfig;
        public IReadOnlyList<WeaponData> Weapons => weapons;

        public GameTables()
        {
            weapons = new List<WeaponData>();
            mapByID = new Dictionary<string, MapData>();
            blocksByMap = new Dictionary<string, List<ArenaBlockData>>();
            spawnPointsByMap = new Dictionary<string, List<ArenaBlockData>>();
            noBlocks = new List<ArenaBlockData>();
        }

        public void Init()
        {
            playerData = (PlayerData)Bind(new PlayerData(), TableNames.PLAYER_TABLE_NAME, TableNames.DEFAULT_ROW_ID);
            powerUpData = (PowerUpData)Bind(new PowerUpData(), TableNames.POWER_UPS_TABLE_NAME, TableNames.DEFAULT_ROW_ID);
            clientConfig = (ClientConfigData)Bind(new ClientConfigData(), TableNames.CLIENT_TABLE_NAME, TableNames.DEFAULT_ROW_ID);

            LoadWeapons();
            LoadMaps();
            LoadArenaBlocks();
        }

        public WeaponData WeaponAt(int weaponIndex)
        {
            if (weaponIndex < 0 || weaponIndex >= weapons.Count)
                return weapons[0];

            return weapons[weaponIndex];
        }

        public bool IsDamageOfAnyWeapon(int damage)
        {
            for (int i = 0; i < weapons.Count; i++)
            {
                if (weapons[i].damage == damage)
                    return true;
            }

            return false;
        }

        public bool TryGetMap(string mapID, out MapData map) => mapByID.TryGetValue(mapID, out map);

        public IReadOnlyList<ArenaBlockData> BlocksOf(string mapID) => blocksByMap.TryGetValue(mapID, out List<ArenaBlockData> blocks) ? blocks : noBlocks;

        public IReadOnlyList<ArenaBlockData> SpawnPointsOf(string mapID) => spawnPointsByMap.TryGetValue(mapID, out List<ArenaBlockData> spawnPoints) ? spawnPoints : noBlocks;

        private void LoadWeapons()
        {
            List<string> weaponIDs = BlueprintRegistry.BlueprintsOf(TableNames.WEAPONS_TABLE_NAME);

            for (int i = 0; i < weaponIDs.Count; i++)
            {
                WeaponData weapon = (WeaponData)Bind(new WeaponData(), TableNames.WEAPONS_TABLE_NAME, weaponIDs[i]);
                int insertIndex = 0;

                while (insertIndex < weapons.Count && weapons[insertIndex].index < weapon.index)
                {
                    insertIndex++;
                }

                weapons.Insert(insertIndex, weapon);
            }

            for (int i = 0; i < weapons.Count; i++)
            {
                if (weapons[i].index != i)
                    throw new BrokenGameDataException($"Table {TableNames.WEAPONS_TABLE_NAME} must number weapons 0, 1, 2... without gaps; found index {weapons[i].index} at position {i}");
            }

            if (weapons.Count == 0)
                throw new BrokenGameDataException($"Table {TableNames.WEAPONS_TABLE_NAME} has no weapons");
        }

        private void LoadMaps()
        {
            List<string> mapIDs = BlueprintRegistry.BlueprintsOf(TableNames.MAPS_TABLE_NAME);

            for (int i = 0; i < mapIDs.Count; i++)
            {
                mapByID.Add(mapIDs[i], (MapData)Bind(new MapData(), TableNames.MAPS_TABLE_NAME, mapIDs[i]));
            }
        }

        private void LoadArenaBlocks()
        {
            List<string> blockIDs = BlueprintRegistry.BlueprintsOf(TableNames.ARENA_BLOCKS_TABLE_NAME);

            for (int i = 0; i < blockIDs.Count; i++)
            {
                ArenaBlockData block = (ArenaBlockData)Bind(new ArenaBlockData(), TableNames.ARENA_BLOCKS_TABLE_NAME, blockIDs[i]);

                if (!mapByID.ContainsKey(block.mapID))
                    throw new BrokenGameDataException($"Table {TableNames.ARENA_BLOCKS_TABLE_NAME} row {blockIDs[i]} uses map {block.mapID}, which is not in {TableNames.MAPS_TABLE_NAME}");

                Dictionary<string, List<ArenaBlockData>> destination = block.IsSpawn ? spawnPointsByMap : blocksByMap;

                if (!destination.TryGetValue(block.mapID, out List<ArenaBlockData> mapBlocks))
                {
                    mapBlocks = new List<ArenaBlockData>();
                    destination.Add(block.mapID, mapBlocks);
                }

                mapBlocks.Add(block);
            }
        }

        private object Bind(object data, string tableName, string rowID)
        {
            BlueprintBinder.Apply(ref data, tableName, rowID);
            return data;
        }
    }
}
