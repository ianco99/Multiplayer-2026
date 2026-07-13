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
        private byte[] args;

        public NetRPCInvoke()
        {
            path = new List<int>();
            rpcId = 0;
            args = new byte[0];
        }

        public NetRPCInvoke(List<int> path, int rpcId, byte[] args)
        {
            this.path = new List<int>(path);
            this.rpcId = rpcId;
            this.args = args ?? new byte[0];
        }

        public List<int> Path => path;
        public int RpcId => rpcId;
        public byte[] Args => args;

        public PacketType GetPacketType()
        {
            return PacketType.RPCInvoke;
        }

        public void SetInvokeData(List<int> path, int rpcId, byte[] args)
        {
            this.path = new List<int>(path);
            this.rpcId = rpcId;
            this.args = args ?? new byte[0];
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

            bytes.AddRange(BitConverter.GetBytes(args.Length));
            bytes.AddRange(args);

            return bytes.ToArray();
        }

        public void LoadData(byte[] message)
        {
            path.Clear();

            int offset = 0;

            int pathCount = BitConverter.ToInt32(message, offset);
            offset += sizeof(int);

            for (int i = 0; i < pathCount; i++)
            {
                path.Add(BitConverter.ToInt32(message, offset));
                offset += sizeof(int);
            }

            rpcId = BitConverter.ToInt32(message, offset);
            offset += sizeof(int);

            int argsLength = BitConverter.ToInt32(message, offset);
            offset += sizeof(int);

            args = new byte[argsLength];
            Buffer.BlockCopy(message, offset, args, 0, argsLength);
        }

        public void LogData()
        {
            NetBananaConsole.Log($"RPC invoke id {rpcId} with path {string.Join(",", path)} and {args.Length} argument bytes");
        }
    }
}
