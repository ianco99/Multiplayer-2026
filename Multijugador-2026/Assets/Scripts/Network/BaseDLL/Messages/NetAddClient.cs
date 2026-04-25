using System;
using System.Collections.Generic;
using System.Text;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.Packets;
using UnityEngine;

namespace Network.Messages
{
    public class NetAddClient : BaseMessage
    {
        public int IDToAdd;
        public string NameToAdd;


        public NetAddClient(int idToAdd, string nameToAdd) : base(PacketType.AddClient)
        {
            IDToAdd = idToAdd;
            NameToAdd = nameToAdd;
        }
        
        public NetAddClient() : base(PacketType.AddClient)
        {
            IDToAdd = 0;
            NameToAdd = null;
        }
        

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();
            
            outData.AddRange(BitConverter.GetBytes((int)PacketType.AddClient));
            outData.AddRange(BitConverter.GetBytes(IDToAdd));
            outData.AddRange(BitConverter.GetBytes(NameToAdd.Length));
                outData.AddRange(Encoding.UTF8.GetBytes(NameToAdd));
            
            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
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

        public override void LogData()
        {
            Debug.Log($"NETADDCLIENT: {NameToAdd} , {IDToAdd}");
        }
    }
}