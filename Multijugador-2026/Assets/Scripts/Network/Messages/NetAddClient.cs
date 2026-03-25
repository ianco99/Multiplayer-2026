using System;
using System.Collections.Generic;
using System.Text;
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
        
        public MessageType GetMessageType()
        {
            return MessageType.AddClient;
        }

        public byte[] Serialize()
        {
            List<byte> outData = new List<byte>();
            
            outData.AddRange(BitConverter.GetBytes((int)MessageType.AddClient));
            outData.AddRange(BitConverter.GetBytes(IDToAdd));
            outData.AddRange(BitConverter.GetBytes(NameToAdd.Length));

            for (int i = 0; i < NameToAdd.Length; i++)
            {
                outData.AddRange(BitConverter.GetBytes(NameToAdd[i]));
            }
            
            return outData.ToArray();
        }

        public void LoadData(byte[] message)
        {
            List<byte> outData = new List<byte>();
        
            IDToAdd = BitConverter.ToInt32(message, 0);
            
            int stringCount = BitConverter.ToInt32(message, 4);
            
            for (int i = 8; i < stringCount; i++)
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