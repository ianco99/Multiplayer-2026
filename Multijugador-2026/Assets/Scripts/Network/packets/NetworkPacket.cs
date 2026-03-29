using System;
using System.Collections.Generic;
using System.Net;

public enum PacketType
{
    HandShake,
    HandShake_OK,
    Error,
    Ping,
    Pong,
    Message,
}


public class NetworkPacket
{
    public bool isPacketEncrypted;
    public MessageType messageType;
    public uint packetId;
    public int clientId;
    public float timeStamp;
    public byte[] payload;
    public int checksum1;
    public int checksum2;

    public NetworkPacket(bool isPacketEncrypted, MessageType messageType, uint packetId, int clientId, float timeStamp,
        byte[] payload, int checksum1, int checksum2)
    {
        this.isPacketEncrypted = isPacketEncrypted;
        this.messageType = messageType;
        this.packetId = packetId;
        this.clientId = clientId;
        this.timeStamp = timeStamp;
        this.payload = payload;
        this.checksum1 = checksum1;
        this.checksum2 = checksum2;
    }

    public NetworkPacket()
    {
    }

    public byte[] SerializePacket(byte[] payload)
    {
        List<byte> outData = new List<byte>();

        outData.AddRange(BitConverter.GetBytes(isPacketEncrypted));

        outData.AddRange(BitConverter.GetBytes((int)messageType));
        outData.AddRange(BitConverter.GetBytes(packetId));
        outData.AddRange(BitConverter.GetBytes(clientId));
        outData.AddRange(BitConverter.GetBytes(timeStamp));

        outData.AddRange(payload);

        outData.AddRange(BitConverter.GetBytes(checksum1));
        outData.AddRange(BitConverter.GetBytes(checksum2));
        return outData.ToArray();
    }

    public static NetworkPacket DeserializePacket(byte[] packet)
    {
        int index = 0;
        
        try
        {
            bool isPacketEncrypted = BitConverter.ToBoolean(packet, index); //Packet Encrypted?
            index += sizeof(bool);
            MessageType messageType = (MessageType)BitConverter.ToInt32(packet, index); //Message Type
            index += sizeof(int);
            uint packetId =  BitConverter.ToUInt32(packet, index); //Packet ID
            index += sizeof(uint);
            int clientId = BitConverter.ToInt32(packet, index); //Client ID
            index += sizeof(int);
            float timeStamp = BitConverter.ToSingle(packet, index); //Time Stamp
            index += sizeof(float);

            int payloadStart = index;
            int payloadEnd =  packet.Length - sizeof(int) * 2;

            List<byte> payload = new List<byte>();

            for (int i = payloadStart; i < payloadEnd; i++)
            {
                payload.Add(packet[i]);
            }

            index = payloadEnd;
            int checkSum1 =  BitConverter.ToInt32(packet, index);    //Checksum 1
            index += sizeof(int);
            int checkSum2 = BitConverter.ToInt32(packet, index);    //Checksum 2
            
            return new NetworkPacket(isPacketEncrypted, messageType, packetId, clientId, timeStamp, payload.ToArray(), checkSum1, checkSum2);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
    }
}