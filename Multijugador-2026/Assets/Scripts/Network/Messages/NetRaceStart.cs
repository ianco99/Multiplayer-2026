using Network.Packets;
using System;

public class NetRaceStart : BaseMessage
{
    public const int ID = 205;

    public NetRaceStart() : base(new PacketType(ID)) { }

    public override byte[] Serialize() => Array.Empty<byte>();

    public override void LoadData(byte[] message) { }

    public override void LogData() { }
}
