using System;
using System.Collections.Generic;
using ianco99.ToolBox.Pool;

namespace Network.Packets
{
    public enum PacketType
    {
        CorruptedMessage = -1,
        HandshakeClient = 0,
        HandshakeServer = 1,
        AddClient = 10,
        ConsoleLog = 30,
        Ping = 40,
        Pong = 41,
        DisconnectNotify = 101,
        DisconnectTimeout = 102,
    }
    
    [Flags]
    public enum PacketMetadata
    {
        Simple = 1,
        Sortable = 2,
        Important = 4,
        Critical = 8,
        Acknowledge = 16,

        ImportantSortable = 6,
        AcknowledgeImportant = 20,
        AcknowledgeImportantSortable = 22,
        AcknowledgeCritical = 24,
    }

    enum ChecksumOperations
    {
        ShiftL = 0,
        ShiftR = 1,
        And = 2,
        Or = 3,
        Not = 4,
    }

    public struct NetworkPacket : IResettable
    {
        public const int CHECKSUM_SIZE = 8;
        
        public bool isPacketEncrypted; //LO ASIGNO YO
        public PacketType packetType; //LO ASIGNO YO
        public PacketMetadata packetMetadata;
        public uint packetId; //
        public int clientId; //LO ASIGNO YO
        //public float timeStamp; //
        public byte[] payload; //LO ASIGNO YO
        public int checksum1; //
        public int checksum2; //

        public NetworkPacket(bool isPacketEncrypted, PacketType packetType, PacketMetadata packetMetadata, uint packetId, int clientId,
            //float timeStamp,
            byte[] payload, int checksum1, int checksum2)
        {
            this.isPacketEncrypted = isPacketEncrypted;
            this.packetType = packetType;
            this.packetMetadata = packetMetadata;
            this.packetId = packetId;
            this.clientId = clientId;
            //this.timeStamp = timeStamp;
            this.payload = payload;
            this.checksum1 = checksum1;
            this.checksum2 = checksum2;
        }

        public byte[] SerializePacket()
        {
            List<byte> outData = new List<byte>();

            outData.AddRange(BitConverter.GetBytes(isPacketEncrypted));

            outData.AddRange(BitConverter.GetBytes((int)packetType));
            outData.AddRange(BitConverter.GetBytes((int)packetMetadata));
            outData.AddRange(BitConverter.GetBytes(packetId));
            outData.AddRange(BitConverter.GetBytes(clientId));
            //outData.AddRange(BitConverter.GetBytes(timeStamp));

            outData.AddRange(payload);

            checksum1 = ProcessChecksum(outData.ToArray());

            outData.AddRange(BitConverter.GetBytes(checksum1));

            checksum2 = ProcessChecksum(outData.ToArray());

            outData.AddRange(BitConverter.GetBytes(checksum2));
            return outData.ToArray();
        }
        
        public byte[] SerializePacket(byte[] payload)
        {
            List<byte> outData = new List<byte>();

            outData.AddRange(BitConverter.GetBytes(isPacketEncrypted));

            outData.AddRange(BitConverter.GetBytes((int)packetType));
            outData.AddRange(BitConverter.GetBytes((int)packetMetadata));
            outData.AddRange(BitConverter.GetBytes(packetId));
            outData.AddRange(BitConverter.GetBytes(clientId));
            //outData.AddRange(BitConverter.GetBytes(timeStamp));

            outData.AddRange(payload);

            checksum1 = ProcessChecksum(outData.ToArray());

            outData.AddRange(BitConverter.GetBytes(checksum1));

            checksum2 = ProcessChecksum(outData.ToArray());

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
                PacketType packetType = (PacketType)BitConverter.ToInt32(packet, index); //Message Type
                index += sizeof(int);

                PacketMetadata packetMetadata = (PacketMetadata)BitConverter.ToInt32(packet, index);
                index += sizeof(int);

                uint packetId = BitConverter.ToUInt32(packet, index); //Packet ID
                index += sizeof(uint);
                int clientId = BitConverter.ToInt32(packet, index); //Client ID
                    index += sizeof(int);
                //float timeStamp = BitConverter.ToSingle(packet, index); //Time Stamp
                //index += sizeof(float);

                int payloadStart = index;
                int payloadEnd = packet.Length - CHECKSUM_SIZE;

                List<byte> payload = new List<byte>();

                for (int i = payloadStart; i < payloadEnd; i++)
                {
                    payload.Add(packet[i]);
                }

                index = payloadEnd;
                int checkSum1 = BitConverter.ToInt32(packet, index); //Checksum 1
                index += sizeof(int);
                int checkSum2 = BitConverter.ToInt32(packet, index); //Checksum 2

                return new NetworkPacket(isPacketEncrypted, packetType, packetMetadata, packetId, clientId, //timeStamp,
                    payload.ToArray(),
                    checkSum1, checkSum2);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        public static int ProcessChecksum(byte[] data)
        {
            int checksum = 0;

            int index = 0;
            byte[] checksumBytes = BitConverter.GetBytes(checksum);

            //TODO: Find a work-around for i++
            //Because it calls for arithmetic module

            for (int i = 0; i < data.Length; i++)
            {
                if (index > 3)
                {
                    index = 0;
                    checksumBytes[index] <<= data[i];
                    checksumBytes[index] <<= data[i];
                }

                checksumBytes[index] ^= data[i];
                checksumBytes[index] <<= data[i];
                checksumBytes[index] |= data[i];

                checksumBytes[index] <<= data[i];
                checksumBytes[index] <<= data[i];
                checksumBytes[index] <<= data[i];
                
                checksumBytes[index] ^= data[i];
                
                //TODO: Find a work-around for index++
                //Because it calls for arithmetic module
                index++;
            }

            checksum = BitConverter.ToInt32(checksumBytes);

            return checksum;
        }

        public void Assign(params object[] parameters)
        {
            this.isPacketEncrypted = (bool)parameters[0];
            this.packetType = (PacketType)parameters[1];
            this.packetMetadata = (PacketMetadata)parameters[2];
            this.packetId = (uint)parameters[3];
            this.clientId = (int)parameters[4];
            //this.timeStamp = (float)parameters[5];
            this.payload = (byte[])parameters[5];
        }

        public void Reset()
        {
            this.isPacketEncrypted = false;
            this.packetType = default;
            this.packetMetadata = default;
            this.packetId = 0;
            this.clientId = 0;
            //this.timeStamp = 0;
            this.payload = null;
            this.checksum1 = 0;
            this.checksum2 = 0;
        }
    }
}