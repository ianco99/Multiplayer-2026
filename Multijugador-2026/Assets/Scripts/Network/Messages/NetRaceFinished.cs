using Network.Packets;
using System;
using System.Collections.Generic;

public class NetRaceFinished : BaseMessage
{
    public const int ID = 207;

    public int winnerCarNetworkId;

    public NetRaceFinished() : base(new PacketType(ID)) { }

    public override byte[] Serialize()
    {
        List<byte> data = new List<byte>();
        data.AddRange(BitConverter.GetBytes(winnerCarNetworkId));
        return data.ToArray();
    }

    public override void LoadData(byte[] message)
    {
        winnerCarNetworkId = BitConverter.ToInt32(message, 0);
    }

    public override void LogData() { }
}
