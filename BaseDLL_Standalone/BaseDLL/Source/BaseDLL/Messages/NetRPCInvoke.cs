using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages
{
    internal class NetRPCInvoke : IMessage
    {
        private List<int> path;
        private int rpcId;

        public NetRPCInvoke()
        {
            path = new List<int>();
            rpcId = 0;
        }

        public NetRPCInvoke(List<int> path, int rpcId)
        {
            this.path = new List<int>(path);
            this.rpcId = rpcId;
        }

        public List<int> Path => path;
        public int RpcId => rpcId;

        public PacketType GetPacketType()
        {
            return PacketType.RPCInvoke;
        }

        public void SetInvokeData(List<int> path, int rpcId)
        {
            this.path = new List<int>(path);
            this.rpcId = rpcId;
        }

        public byte[] Serialize()
        {
            List<byte> bytes = new List<byte>();

            bytes.AddRange(BitConverter.GetBytes(path.Count));

            for (int i = 0; i < path.Count; i++)
            {
                bytes.AddRange(BitConverter.GetBytes(path[i]));
            }

            bytes.AddRange(BitConverter.GetBytes(rpcId));

            return bytes.ToArray();
        }

        public void LoadData(byte[] message)
        {
            path.Clear();

            int pathCount = BitConverter.ToInt32(message, 0);

            for (int i = 0; i < pathCount; i++)
            {
                path.Add(BitConverter.ToInt32(message, 4 + (i * 4)));
            }

            rpcId = BitConverter.ToInt32(message, 4 + (pathCount * 4));
        }

        public void LogData()
        {
            NetBananaConsole.Log($"RPC invoke id {rpcId} with path {string.Join(",", path)}");
        }
    }
}
