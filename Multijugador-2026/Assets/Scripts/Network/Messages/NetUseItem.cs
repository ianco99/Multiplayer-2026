using Network.Packets;
using System;
using System.Collections.Generic;

public class NetUseItem : BaseMessage
{
    public const int ID = 203;

    public int itemType;
    public float posX;
    public float posY;
    public float posZ;
    public float yaw;

    public NetUseItem() : base(new PacketType(ID)) { }

    public override byte[] Serialize()
    {
        List<byte> data = new List<byte>();
        data.AddRange(BitConverter.GetBytes(itemType));
        data.AddRange(BitConverter.GetBytes(posX));
        data.AddRange(BitConverter.GetBytes(posY));
        data.AddRange(BitConverter.GetBytes(posZ));
        data.AddRange(BitConverter.GetBytes(yaw));
        return data.ToArray();
    }

    public override void LoadData(byte[] message)
    {
        int i = 0;
        itemType = BitConverter.ToInt32(message, i); i += 4;
        posX = BitConverter.ToSingle(message, i); i += 4;
        posY = BitConverter.ToSingle(message, i); i += 4;
        posZ = BitConverter.ToSingle(message, i); i += 4;
        yaw = BitConverter.ToSingle(message, i);
    }

    public override void LogData() { }
}
