using Network.Packets;
using System;
using System.Collections.Generic;

public class NetItemBoxClaim : BaseMessage
{
    public const int ID = 201;

    public int boxNetworkId;

    public NetItemBoxClaim() : base(new PacketType(ID)) { }

    public override byte[] Serialize()
    {
        List<byte> data = new List<byte>();
        data.AddRange(BitConverter.GetBytes(boxNetworkId));
        return data.ToArray();
    }

    public override void LoadData(byte[] message)
    {
        boxNetworkId = BitConverter.ToInt32(message, 0);
    }

    public override void LogData() { }
}
