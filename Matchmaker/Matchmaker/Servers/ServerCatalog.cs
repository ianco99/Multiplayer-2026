using System;
using System.Collections.Generic;
using System.IO;
using ianco99.ToolBox.Blueprints;
using ianco99.ToolBox.Services;
using Matchmaker.Tables;
using NetBanana;
using NetBanana.Logs;
using NetBanana.Transport;

namespace Matchmaker.Servers
{
    internal sealed class ServerCatalog : IService
    {
        public bool IsPersistance => false;

        private BlueprintRegistry BlueprintRegistry => ServiceProvider.Instance.GetService<BlueprintRegistry>();
        private BlueprintBinder BlueprintBinder => ServiceProvider.Instance.GetService<BlueprintBinder>();

        private readonly Dictionary<(NetworkAuthorityMode authority, TransportKind transport), ServerData> serverByKind;

        public ServerCatalog()
        {
            serverByKind = new Dictionary<(NetworkAuthorityMode authority, TransportKind transport), ServerData>();
        }

        public void Init()
        {
            List<string> serverIDs = BlueprintRegistry.BlueprintsOf(TableNames.SERVERS_TABLE_NAME);

            for (int i = 0; i < serverIDs.Count; i++)
            {
                object boundServer = new ServerData();
                BlueprintBinder.Apply(ref boundServer, TableNames.SERVERS_TABLE_NAME, serverIDs[i]);
                ServerData server = (ServerData)boundServer;

                if (serverByKind.ContainsKey((server.authority, server.transport)))
                    throw new DuplicateServerEntryException($"Table {TableNames.SERVERS_TABLE_NAME} has two rows for {server.authority} over {server.transport} (row {serverIDs[i]})");

                serverByKind.Add((server.authority, server.transport), server);
                string executablePath = ExecutablePathOf(server);

                if (File.Exists(executablePath))
                    NetBananaConsole.Log($"Server {serverIDs[i]}: {server.authority} over {server.transport} -> {executablePath}");
                else
                    NetBananaConsole.Warning($"Server {serverIDs[i]}: {executablePath} does not exist yet; matches for {server.authority} over {server.transport} will be rejected");
            }
        }

        public bool Supports(NetworkAuthorityMode authority, TransportKind transport) => serverByKind.ContainsKey((authority, transport));

        public bool TryGetServer(NetworkAuthorityMode authority, TransportKind transport, out ServerData server)
        {
            return serverByKind.TryGetValue((authority, transport), out server);
        }

        public string ExecutablePathOf(ServerData server)
        {
            return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, server.executable));
        }
    }
}
