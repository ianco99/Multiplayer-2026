using Network.Packets;
using System;
using System.Collections.Generic;
using NetBanana.Logs;

public class NetCarState : BaseMessage
{
    public const int ID = 200;

    public int networkId;
    public float posX;
    public float posY;
    public float posZ;
    public float yaw;

    public NetCarState() : base(new PacketType(ID)) { }

    public override byte[] Serialize()
    {
        List<byte> data = new List<byte>();
        data.AddRange(BitConverter.GetBytes(networkId));
        data.AddRange(BitConverter.GetBytes(posX));
        data.AddRange(BitConverter.GetBytes(posY));
        data.AddRange(BitConverter.GetBytes(posZ));
        data.AddRange(BitConverter.GetBytes(yaw));
        return data.ToArray();
    }

    public override void LoadData(byte[] message)
    {
        int i = 0;
        networkId = BitConverter.ToInt32(message, i); i += 4;
        posX = BitConverter.ToSingle(message, i); i += 4;
        posY = BitConverter.ToSingle(message, i); i += 4;
        posZ = BitConverter.ToSingle(message, i); i += 4;
        yaw = BitConverter.ToSingle(message, i);
    }

    public override void LogData() { }
}
