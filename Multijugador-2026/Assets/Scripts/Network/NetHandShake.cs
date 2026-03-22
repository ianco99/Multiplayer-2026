using System;
using System.Collections.Generic;
using UnityEngine;

public class NetHandShake : IMessage
{
    private int data;

    public NetHandShake(int b)
    {
        data = b;
    }

    public NetHandShake()
    {
        data = 0;
    }
    
    public MessageType GetMessageType()
    {
        return MessageType.Handshake_Client;
    }

    public byte[] Serialize()
    {
        List<byte> outData = new List<byte>();

        outData.AddRange(BitConverter.GetBytes((int)GetMessageType()));
        outData.AddRange(BitConverter.GetBytes(data));

        return outData.ToArray();
    }

    public void LoadData(byte[] message)
    {
        data = BitConverter.ToInt32(message, 4);
    }

    public void LogData()
    {
        Debug.Log($"NETHANDSHAKE: {data}");
    }
}