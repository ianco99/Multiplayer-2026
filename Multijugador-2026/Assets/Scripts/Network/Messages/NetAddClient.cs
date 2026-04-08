using System;
using System.Collections.Generic;
using System.Text;
using Network.Packets;
using UnityEngine;

namespace Network.Messages
{
    public class NetAddClient : IMessage
    {
        public int IDToAdd;
        public string NameToAdd;

        public NetAddClient(int idToAdd, string nameToAdd)
        {
            IDToAdd = idToAdd;
            NameToAdd = nameToAdd;
        }
        
        public NetAddClient()
        {
            IDToAdd = 0;
            NameToAdd = null;
        }
        
        public PacketType GetMessageType()
        {
            return PacketType.AddClient;
        }

        public byte[] Serialize()
        {
            List<byte> outData = new List<byte>();
            
            outData.AddRange(BitConverter.GetBytes((int)PacketType.AddClient));
            outData.AddRange(BitConverter.GetBytes(IDToAdd));
            outData.AddRange(BitConverter.GetBytes(NameToAdd.Length));
                outData.AddRange(Encoding.UTF8.GetBytes(NameToAdd));
            
            return outData.ToArray();
        }

        public void LoadData(byte[] message)
        {
            List<byte> outData = new List<byte>();
        
            IDToAdd = BitConverter.ToInt32(message, 4);
            
            int stringCount = BitConverter.ToInt32(message, 8);
            
            for (int i = 12; i < 12 + stringCount; i++)
            {
                outData.Add(message[i]);
            }
        
            string nameData = Encoding.UTF8.GetString(outData.ToArray());
            NameToAdd = nameData;
        }

        public void LogData()
        {
            Debug.Log($"NETADDCLIENT: {NameToAdd} , {IDToAdd}");
        }
    }
}