using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;
using System.Text;

namespace NetBanana.Messages
{
    public class NetMatchFound : BaseMessage
    {
        public string serverIp;
        public int serverPort;

        public NetMatchFound(string ip, int port) : base(PacketType.MatchFound)
        {
            serverIp = ip;
            serverPort = port;
        }

        public NetMatchFound() : base(PacketType.MatchFound)
        {
            serverIp = default;
            serverPort = default;
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();

            byte[] ipBytes = Encoding.UTF8.GetBytes(serverIp);
            outData.AddRange(BitConverter.GetBytes(ipBytes.Length));
            outData.AddRange(ipBytes);
            outData.AddRange(BitConverter.GetBytes(serverPort));

            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            int index = 0;
            int ipLength = BitConverter.ToInt32(message, index);
            index += sizeof(int);

            serverIp = Encoding.UTF8.GetString(message, index, ipLength);
            index += ipLength;

            serverPort = BitConverter.ToInt32(message, index);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NETMATCHFOUND: Server={serverIp}:{serverPort}");
        }
    }
}