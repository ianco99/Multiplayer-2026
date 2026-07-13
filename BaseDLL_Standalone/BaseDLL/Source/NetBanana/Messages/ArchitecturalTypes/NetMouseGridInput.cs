using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages.ArchitecturalTypes
{
    public class NetMouseGridInput : BaseMessage
    {
        public int mouseClick;
        public int mouseWorldPosX;
        public int mouseWorldPosY;

        public NetMouseGridInput(int mouseClickButton, int mouseX, int mouseY) : base(PacketType.MouseGridInput)
        {
            mouseClick = mouseClickButton;
            mouseWorldPosX = mouseX;
            mouseWorldPosY = mouseY;
        }

        public NetMouseGridInput() : base(PacketType.MouseGridInput)
        {
            mouseClick = 0;
            mouseWorldPosX = 0;
            mouseWorldPosY = 0;
        }

        public override void LoadData(byte[] message)
        {
            mouseClick = BitConverter.ToInt32(message, 0);

            mouseWorldPosX = BitConverter.ToInt32(message, 4);
            mouseWorldPosY = BitConverter.ToInt32(message, 8);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NetMouseGridInput mode={mouseClick} target=({mouseWorldPosX},{mouseWorldPosY})");
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();

            outData.AddRange(BitConverter.GetBytes(mouseClick));
            outData.AddRange(BitConverter.GetBytes(mouseWorldPosX));
            outData.AddRange(BitConverter.GetBytes(mouseWorldPosY));

            return outData.ToArray();
        }
    }
}
