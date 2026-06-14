using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;
using System.Text;

namespace NetBanana.Messages
{
    public class NetMatchRequestRejected : BaseMessage
    {
        public string reason;

        public NetMatchRequestRejected(string reason) : base(PacketType.MatchRequestRejected)
        {
            this.reason = reason;
        }

        public NetMatchRequestRejected() : base(PacketType.MatchRequestRejected)
        {
            reason = null;
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();
            byte[] reasonBytes = Encoding.UTF8.GetBytes(reason ?? string.Empty);
            outData.AddRange(BitConverter.GetBytes(reasonBytes.Length));
            outData.AddRange(reasonBytes);
            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            int reasonLength = BitConverter.ToInt32(message, 0);
            reason = Encoding.UTF8.GetString(message, sizeof(int), reasonLength);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NETMATCHREQUESTREJECTED: reason={reason}");
        }
    }
}