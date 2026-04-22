using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using Network.Events;
using UnityEngine;

namespace Network.Packets
{
    internal sealed class NetworkMessageSecurity
    {
        public long key;
        public NetworkRandomNumberGenerator ivGenerator;
    }

    internal sealed class NetworkRandomRegistry : IService
    {
        public bool IsPersistance => true;

        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        private Dictionary<int, Dictionary<PacketType, NetworkMessageSecurity>> clientToSecurity = new Dictionary<int, Dictionary<PacketType, NetworkMessageSecurity>>();

        private Dictionary<int, Dictionary<PacketType, SortedDictionary<uint, long>>> networkNumberGenerators =
            new Dictionary<int, Dictionary<PacketType, SortedDictionary<uint, long>>>();

        private List<PacketType> packetTypesToSecure = new List<PacketType>();

        private long _seed;

        private byte[] byteBuffer = new byte[8];
        private long _longBuffer = 0;

        private Dictionary<int, NetworkRandomNumberGenerator> randomGenerator = new Dictionary<int, NetworkRandomNumberGenerator>();


        internal NetworkRandomRegistry()
        {
            EventBus.Subscribe<CreatedPacketTypeClassEvent>(HandlePacketTypeClassCreated);
        }

        public void SetSeed(long seed, int clientid)
        {
            _seed = seed;
            Debug.Log("set seed");

            foreach (KeyValuePair<int, Client> item in NetworkService.Connections)
            {
                if (clientid == item.Key)
                {
                    //TODO: Check if client already existed and troubleshoot it
                    randomGenerator.Add(item.Key, new NetworkRandomNumberGenerator(_seed));

                    for (int i = 0; i < packetTypesToSecure.Count; i++)
                    {
                        GenerateEncryptionSecurity(item.Key, packetTypesToSecure[i]);
                    }
                }
            }
        }

        private void HandlePacketTypeClassCreated(in CreatedPacketTypeClassEvent createdPacketTypeClassEvent)
        {
            Debug.Log("packet type created");

            packetTypesToSecure.Add(createdPacketTypeClassEvent.PacketType);
        }

        

        private void GenerateEncryptionSecurity(int clientid, PacketType packetType)
        {
            Debug.Log($"waoskers{packetType}");
            NetworkRandomNumberGenerator randomGen = randomGenerator[clientid];

            clientToSecurity.Add(clientid, new Dictionary<PacketType, NetworkMessageSecurity>());
            clientToSecurity[clientid].Add(packetType, new NetworkMessageSecurity());

            _longBuffer = randomGen.GetLong(byteBuffer);

            clientToSecurity[clientid][packetType].key = _longBuffer;
            clientToSecurity[clientid][packetType].ivGenerator = new NetworkRandomNumberGenerator(_longBuffer);
        }

        private void GenerateDecryptionSecurity(int clientid, PacketType packetType)
        {

        }

    }
}