using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;
using System.Text;

namespace NetBanana.Messages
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
            
            outData.AddRange(BitConverter.GetBytes(PacketType.AddClient.Value));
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
            NetBananaConsole.Log($"NETADDCLIENT: {NameToAdd} , {IDToAdd}");
        }
    }
}