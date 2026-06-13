using NetBanana.Logs;
using NetBanana.Packets;
using NetBanana.Reflection;
using System;
using System.Collections.Generic;
using System.Text;

namespace BaseDLL.Source.BaseDLL.Messages
{
    internal class NetReplicate : IMessage
    {
        private List<int> path;
        private (Node, object) newValue;

        public PacketType GetPacketType()
        {
            return PacketType.ReplicateField;
        }

        public void LoadData(byte[] message)
        {

        }

        public void LogData()
        {
            NetBananaConsole.Error("THIS IS A TODO");
        }

        public byte[] Serialize()
        {
            List<byte> bytes = new List<byte>();

            bytes.AddRange(BitConverter.GetBytes(path.Count));

            for (int i = 0; i < path.Count; i++)
            {
                bytes.AddRange(BitConverter.GetBytes(path[i]));
            }

            bytes.AddRange(Node));

            return new byte[0];
        }
    }
}
