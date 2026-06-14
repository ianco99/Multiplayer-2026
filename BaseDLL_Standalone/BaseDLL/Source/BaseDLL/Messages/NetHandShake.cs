using NetBanana.Logs;
using NetBanana.Packets;
using System.Collections.Generic;
using System.Text;

namespace NetBanana.Messages
{
    public class NetHandShake : BaseMessage
    {
        public string clientName;

        public NetHandShake(string b) : base(PacketType.HandshakeClient)
        {
            clientName = b;
        }

        public NetHandShake() : base(PacketType.HandshakeClient)
        {
            clientName = null;
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();

            outData.AddRange(Encoding.UTF8.GetBytes(clientName));

            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            List<byte> outData = new List<byte>();

            for (int i = 0; i < message.Length; i++)
            {
                outData.Add(message[i]);
            }

            string nameData = Encoding.UTF8.GetString(outData.ToArray());
            clientName = nameData;
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NETHANDSHAKE: {clientName}");
        }
    }
}