using Network.Packets;
using System;
using System.Collections.Generic;

public class NetItemAwarded : BaseMessage
{
    public const int ID = 202;

    public int itemType;

    public NetItemAwarded() : base(new PacketType(ID)) { }

    public override byte[] Serialize()
    {
        List<byte> data = new List<byte>();
        data.AddRange(BitConverter.GetBytes(itemType));
        return data.ToArray();
    }

    public override void LoadData(byte[] message)
    {
        itemType = BitConverter.ToInt32(message, 0);
    }

    public override void LogData() { }
}
