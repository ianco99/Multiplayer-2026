using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;
using System.Net;

namespace NetBanana.Messages
{
    public class NetServerRedirect : BaseMessage
    {
        public int addressLength;
        public byte[] address;
        public int port;

        public NetServerRedirect(byte[] address, int port) : base(PacketType.ServerRedirect)
        {
            this.addressLength = address.Length;
            this.address = address;
            this.port = port;
        }

        public NetServerRedirect() : base(PacketType.ServerRedirect)
        {
        }

        public override void LoadData(byte[] message)
        {
            addressLength = BitConverter.ToInt32(message, 0);
            address = message.AsSpan(4, addressLength).ToArray();
            port = BitConverter.ToInt32(message, 4 + addressLength);
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();

            outData.AddRange(BitConverter.GetBytes(addressLength));
            outData.AddRange(address);
            outData.AddRange(BitConverter.GetBytes(port));

            return outData.ToArray();
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NET SERVER REDIRECT: {new IPAddress(address)}:{port}");
        }
    }
}
