using System;
using System.Collections.Generic;
using Network.Packets;
using UnityEngine;

public class NetVector3 : IMessage
{
    private static ulong lastMsgID = 0;
    private Vector3 data;

    public NetVector3(Vector3 data)
    {
        this.data = data;
    }

    public void LoadData(byte[] message)
    {
        data.x = BitConverter.ToSingle(message, 8);
        data.y = BitConverter.ToSingle(message, 12);
        data.z = BitConverter.ToSingle(message, 16);
    }

    public void LogData()
    {
        throw new NotImplementedException();
    }

    public PacketType GetMessageType()
    {
        return PacketType.ConsoleLog;
    }

    public byte[] Serialize()
    {
        List<byte> outData = new List<byte>();

        outData.AddRange(BitConverter.GetBytes((int)GetMessageType()));
        outData.AddRange(BitConverter.GetBytes(lastMsgID++));
        outData.AddRange(BitConverter.GetBytes(data.x));
        outData.AddRange(BitConverter.GetBytes(data.y));
        outData.AddRange(BitConverter.GetBytes(data.z));

        return outData.ToArray();
    }
}