using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;
using System.Text;

namespace NetBanana.Messages
{
    public class NetChat : BaseMessage
    {
        public int senderClientId;
        public string senderName;
        public string text;

        public NetChat(int senderClientId, string senderName, string text) : base(PacketType.Chat)
        {
            this.senderClientId = senderClientId;
            this.senderName = senderName;
            this.text = text;
        }

        public NetChat() : base(PacketType.Chat)
        {
            senderClientId = -1;
            senderName = string.Empty;
            text = string.Empty;
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();

            outData.AddRange(BitConverter.GetBytes(senderClientId));

            WriteString(outData, senderName);
            WriteString(outData, text);

            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            int offset = 0;

            senderClientId = BitConverter.ToInt32(message, offset);
            offset += sizeof(int);

            senderName = ReadString(message, ref offset);
            text = ReadString(message, ref offset);
        }

        private static void WriteString(List<byte> outData, string value)
        {
            byte[] textBytes = Encoding.UTF8.GetBytes(value ?? string.Empty);

            outData.AddRange(BitConverter.GetBytes(textBytes.Length));
            outData.AddRange(textBytes);
        }

        private static string ReadString(byte[] message, ref int offset)
        {
            int length = BitConverter.ToInt32(message, offset);
            offset += sizeof(int);

            string value = Encoding.UTF8.GetString(message, offset, length);
            offset += length;

            return value;
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NETCHAT: sender={senderClientId} name=\"{senderName}\" text=\"{text}\"");
        }
    }
}
