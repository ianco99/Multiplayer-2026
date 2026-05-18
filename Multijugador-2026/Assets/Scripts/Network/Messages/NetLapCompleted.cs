using Network.Packets;
using System;
using System.Collections.Generic;

public class NetLapCompleted : BaseMessage
{
    public const int ID = 206;

    public int carNetworkId;
    public int newLapCount;

    public NetLapCompleted() : base(new PacketType(ID)) { }

    public override byte[] Serialize()
    {
        List<byte> data = new List<byte>();
        data.AddRange(BitConverter.GetBytes(carNetworkId));
        data.AddRange(BitConverter.GetBytes(newLapCount));
        return data.ToArray();
    }

    public override void LoadData(byte[] message)
    {
        int i = 0;
        carNetworkId = BitConverter.ToInt32(message, i); i += 4;
        newLapCount = BitConverter.ToInt32(message, i);
    }

    public override void LogData() { }
}
