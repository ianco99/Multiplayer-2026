using Network.Packets;
using System;
using System.Collections.Generic;

public class NetCarEffect : BaseMessage
{
    public const int ID = 204;

    public const int EFFECT_SPIN = 0;
    public const int EFFECT_HALF_SPEED = 1;
    public const int EFFECT_STOPPED = 2;

    public int targetCarNetworkId;
    public int effectType;
    public float duration;

    public NetCarEffect() : base(new PacketType(ID)) { }

    public override byte[] Serialize()
    {
        List<byte> data = new List<byte>();
        data.AddRange(BitConverter.GetBytes(targetCarNetworkId));
        data.AddRange(BitConverter.GetBytes(effectType));
        data.AddRange(BitConverter.GetBytes(duration));
        return data.ToArray();
    }

    public override void LoadData(byte[] message)
    {
        int i = 0;
        targetCarNetworkId = BitConverter.ToInt32(message, i); i += 4;
        effectType = BitConverter.ToInt32(message, i); i += 4;
        duration = BitConverter.ToSingle(message, i);
    }

    public override void LogData() { }
}
