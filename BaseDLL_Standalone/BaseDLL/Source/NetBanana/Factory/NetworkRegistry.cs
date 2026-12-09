using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ianco99.ToolBox.Services;
using NetBanana.Packets;
using NetBanana.Sync;

namespace NetBanana.Factory
{
    internal sealed class NetworkRegistry
    {
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();

        [Net(0, PacketMetadata.Critical)] private List<NetworkRecord> records = new List<NetworkRecord>();

        public IReadOnlyList<NetworkRecord> Records => records;

        public void AddRecord(NetworkRecord record)
        {
            records.Add(record);
        }

        public bool TryGetRecord(uint networkID, out NetworkRecord record)
        {
            for (int i = 0; i < records.Count; i++)
            {
                if (records[i].networkID != networkID)
                    continue;

                record = records[i];
                return true;
            }

            record = default;
            return false;
        }

        public void SetState(uint networkID, int state)
        {
            for (int i = 0; i < records.Count; i++)
            {
                if (records[i].networkID != networkID)
                    continue;

                NetworkRecord record = records[i];
                record.state = state;
                records[i] = record;
                return;
            }
        }

        [RPC(0, RPCTarget.Authority, PacketMetadata.Critical)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void RequestSpawn(int typeID)
        {
            NetworkFactory.SpawnForInvoker(typeID);
        }

        [RPC(1, RPCTarget.Authority, PacketMetadata.Critical)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void RequestDespawn(uint networkID)
        {
            NetworkFactory.DespawnForInvoker(networkID);
        }
    }
}
