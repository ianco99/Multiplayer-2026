using System.Collections.Generic;
using System.IO;
using ianco99.ToolBox.Services;

namespace ianco99.ToolBox.Blueprints
{
    public sealed class BlueprintRegistry : IService
    {
        private const string TABLE_SEARCH_PATTERN = "*.csv";

        public bool IsPersistance => true;

        private readonly Dictionary<string, BlueprintData> blueprintDataByTable;
        public Dictionary<string, BlueprintData> BlueprintDataByTable => blueprintDataByTable;

        public BlueprintRegistry(string blueprintsFolder)
        {
            blueprintDataByTable = new Dictionary<string, BlueprintData>();

            if (!Directory.Exists(blueprintsFolder))
                throw new DirectoryNotFoundException($"Blueprints folder not found: {blueprintsFolder}");

            foreach (string tablePath in Directory.GetFiles(blueprintsFolder, TABLE_SEARCH_PATTERN))
            {
                string tableName = Path.GetFileNameWithoutExtension(tablePath);
                blueprintDataByTable.Add(tableName, new BlueprintData(tableName, File.ReadAllText(tablePath)));
            }
        }

        public bool ContainsTable(string blueprintTable) => blueprintDataByTable.ContainsKey(blueprintTable);
        public List<string> BlueprintsOf(string blueprintTable) => blueprintDataByTable[blueprintTable].BlueprintIDs;
        public List<string> ParametersOf(string blueprintTable) => blueprintDataByTable[blueprintTable].Parameters;
        public string this[string blueprintTable, string blueprintID, string parameter] => blueprintDataByTable[blueprintTable][blueprintID, parameter];
    }
}
