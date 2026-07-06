using NetBanana.BaseDLL;
using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;
using System.Text;

namespace NetBanana.Messages
{
    public class NetMatchRequest : BaseMessage
    {
        public string clientName;
        public int trackId;
        public NetworkAuthorityMode mode;

        public NetMatchRequest(string name, int track, NetworkAuthorityMode mode) : base(PacketType.MatchRequest)
        {
            clientName = name;
            trackId = track;
            this.mode = mode;
        }

        public NetMatchRequest() : base(PacketType.MatchRequest)
        {
            clientName = null;
            trackId = -1;
            mode = NetworkAuthorityMode.ClientAuthoritative;
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();

            byte[] nameBytes = Encoding.UTF8.GetBytes(clientName);
            outData.AddRange(BitConverter.GetBytes(nameBytes.Length));
            outData.AddRange(nameBytes);
            outData.AddRange(BitConverter.GetBytes(trackId));
            outData.AddRange(BitConverter.GetBytes((int)mode));

            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            int index = 0;
            int nameLength = BitConverter.ToInt32(message, index);
            index += sizeof(int);

            clientName = Encoding.UTF8.GetString(message, index, nameLength);
            index += nameLength;

            trackId = BitConverter.ToInt32(message, index);
            index += sizeof(int);

            mode = (NetworkAuthorityMode)BitConverter.ToInt32(message, index);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NETMATCHREQUEST: Name={clientName}, Track={trackId}, Mode={mode}");
        }
    }
}