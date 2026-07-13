using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;
using System.Text;

namespace NetBanana.Messages
{
    public class NetCommandRejected : BaseMessage
    {
        public int CommandId;
        public string Reason;

        public NetCommandRejected(int commandId, string reason) : base(PacketType.CommandRejected)
        {
            CommandId = commandId;
            Reason = reason;
        }

        public NetCommandRejected() : base(PacketType.CommandRejected)
        {
            CommandId = 0;
            Reason = null;
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();
            outData.AddRange(BitConverter.GetBytes(CommandId));
            byte[] reasonBytes = Encoding.UTF8.GetBytes(Reason ?? string.Empty);
            outData.AddRange(BitConverter.GetBytes(reasonBytes.Length));
            outData.AddRange(reasonBytes);
            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            int index = 0;
            CommandId = BitConverter.ToInt32(message, index);
            index += sizeof(int);

            int reasonLength = BitConverter.ToInt32(message, index);
            index += sizeof(int);

            Reason = Encoding.UTF8.GetString(message, index, reasonLength);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NETCOMMANDREJECTED: CommandId={CommandId}, Reason={Reason}");
        }
    }
}
