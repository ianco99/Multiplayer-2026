using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;
using System.Text;

namespace NetBanana.Messages
{
    public class NetGameplayTest : BaseMessage
    {
        public int senderClientId;
        public string text;

        public NetGameplayTest(int senderClientId, string text) : base(PacketType.GameplayTest)
        {
            this.senderClientId = senderClientId;
            this.text = text;
        }

        public NetGameplayTest() : base(PacketType.GameplayTest) { }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();
            outData.AddRange(BitConverter.GetBytes(senderClientId));
            byte[] textBytes = Encoding.UTF8.GetBytes(text ?? string.Empty);
            outData.AddRange(BitConverter.GetBytes(textBytes.Length));
            outData.AddRange(textBytes);
            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            senderClientId = BitConverter.ToInt32(message, 0);
            int textLen = BitConverter.ToInt32(message, sizeof(int));
            text = Encoding.UTF8.GetString(message, sizeof(int) * 2, textLen);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NETGAMEPLAYTEST: sender={senderClientId} text=\"{text}\"");
        }
    }
}
