using System;
using System.Collections.Generic;

namespace Network.Packets
{
    [Flags]
    enum PacketMetaData
    {
        None = 1 << 0,
        Sortable = 1 << 1,
        Important = 1 << 2,
        Critical = 1 << 3,
    }

    enum ChecksumOperations
    {
        ShiftL = 0,
        ShiftR = 1,
        And = 2,
        Or = 3,
        Not = 4,
    }

    public class NetworkPacket
    {
        public bool isPacketEncrypted; //LO ASIGNO YO
        public PacketType PacketType; //LO ASIGNO YO

        public uint packetId; //
        public int clientId; //LO ASIGNO YO
        public float timeStamp; //
        public byte[] payload; //LO ASIGNO YO
        public int checksum1; //
        public int checksum2; //

        public NetworkPacket(bool isPacketEncrypted, PacketType packetType, uint packetId, int clientId,
            float timeStamp,
            byte[] payload, int checksum1, int checksum2)
        {
            this.isPacketEncrypted = isPacketEncrypted;
            this.PacketType = packetType;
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

            outData.AddRange(BitConverter.GetBytes((int)PacketType));
            outData.AddRange(BitConverter.GetBytes(packetId));
            outData.AddRange(BitConverter.GetBytes(clientId));
            outData.AddRange(BitConverter.GetBytes(timeStamp));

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
                uint packetId = BitConverter.ToUInt32(packet, index); //Packet ID
                index += sizeof(uint);
                int clientId = BitConverter.ToInt32(packet, index); //Client ID
                index += sizeof(int);
                float timeStamp = BitConverter.ToSingle(packet, index); //Time Stamp
                index += sizeof(float);

                int payloadStart = index;
                int payloadEnd = packet.Length - sizeof(int) * 2;

                List<byte> payload = new List<byte>();

                for (int i = payloadStart; i < payloadEnd; i++)
                {
                    payload.Add(packet[i]);
                }

                index = payloadEnd;
                int checkSum1 = BitConverter.ToInt32(packet, index); //Checksum 1
                index += sizeof(int);
                int checkSum2 = BitConverter.ToInt32(packet, index); //Checksum 2

                return new NetworkPacket(isPacketEncrypted, packetType, packetId, clientId, timeStamp,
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
                
                index++;
            }

            checksum = BitConverter.ToInt32(checksumBytes);

            return checksum;
        }
    }
}