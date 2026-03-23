using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class NetHandShake : IMessage
{
    public string clientName;

    public NetHandShake(string b)
    {
        clientName = b;
    }

    public NetHandShake()
    {
        clientName = null;
    }

    public MessageType GetMessageType()
    {
        return MessageType.Handshake_Client;
    }

    public byte[] Serialize()
    {
        List<byte> outData = new List<byte>();

        outData.AddRange(BitConverter.GetBytes((int)GetMessageType()));

        
        outData.AddRange(Encoding.UTF8.GetBytes(clientName));

        return outData.ToArray();
    }

    public void LoadData(byte[] message)
    {
        List<byte> outData = new List<byte>();
        
        for (int i = 4; i < message.Length; i++)
        {
            outData.Add(message[i]);
        }
        
        string nameData = Encoding.UTF8.GetString(outData.ToArray());
        clientName = nameData;
    }

    public void LogData()
    {
        Debug.Log($"NETHANDSHAKE: {clientName}");
    }
}