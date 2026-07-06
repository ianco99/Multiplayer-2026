using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages
{
    public class NetCommandRequest : BaseMessage
    {
        public int CommandId;
        public byte[] Args;

        public NetCommandRequest(int commandId, byte[] args) : base(PacketType.CommandRequest)
        {
            CommandId = commandId;
            Args = args ?? Array.Empty<byte>();
        }

        public NetCommandRequest() : base(PacketType.CommandRequest)
        {
            CommandId = 0;
            Args = Array.Empty<byte>();
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();
            outData.AddRange(BitConverter.GetBytes(CommandId));
            outData.AddRange(BitConverter.GetBytes(Args.Length));
            outData.AddRange(Args);
            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            int index = 0;
            CommandId = BitConverter.ToInt32(message, index);
            index += sizeof(int);

            int argsLength = BitConverter.ToInt32(message, index);
            index += sizeof(int);

            Args = new byte[argsLength];
            Array.Copy(message, index, Args, 0, argsLength);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NETCOMMANDREQUEST: CommandId={CommandId}, ArgsLength={Args.Length}");
        }
    }
}
