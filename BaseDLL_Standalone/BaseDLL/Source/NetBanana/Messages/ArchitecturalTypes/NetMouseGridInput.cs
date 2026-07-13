using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages.ArchitecturalTypes
{
    public class NetMouseGridInput : BaseMessage
    {
        public int mouseClick;
        public int originX;
        public int originY;
        public int mouseWorldPosX;
        public int mouseWorldPosY;

        public NetMouseGridInput(int mouseClickButton, int selectedX, int selectedY, int mouseX, int mouseY) : base(PacketType.MouseGridInput)
        {
            mouseClick = mouseClickButton;
            originX = selectedX;
            originY = selectedY;
            mouseWorldPosX = mouseX;
            mouseWorldPosY = mouseY;
        }

        public NetMouseGridInput() : base(PacketType.MouseGridInput)
        {
            mouseClick = 0;
            originX = 0;
            originY = 0;
            mouseWorldPosX = 0;
            mouseWorldPosY = 0;
        }

        public override void LoadData(byte[] message)
        {
            mouseClick = BitConverter.ToInt32(message, 0);

            originX = BitConverter.ToInt32(message, 4);
            originY = BitConverter.ToInt32(message, 8);

            mouseWorldPosX = BitConverter.ToInt32(message, 12);
            mouseWorldPosY = BitConverter.ToInt32(message, 16);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NetMouseGridInput mode={mouseClick} origin=({originX},{originY}) target=({mouseWorldPosX},{mouseWorldPosY})");
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();

            outData.AddRange(BitConverter.GetBytes(mouseClick));
            outData.AddRange(BitConverter.GetBytes(originX));
            outData.AddRange(BitConverter.GetBytes(originY));
            outData.AddRange(BitConverter.GetBytes(mouseWorldPosX));
            outData.AddRange(BitConverter.GetBytes(mouseWorldPosY));

            return outData.ToArray();
        }
    }
}
