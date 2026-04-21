using System;
using System.Collections.Generic;
using ianco99.ToolBox.Services;
using Network.BaseDLL;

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

        private Dictionary<int, Dictionary<PacketType, NetworkMessageSecurity>> clientToSecurity = new Dictionary<int, Dictionary<PacketType, NetworkMessageSecurity>>();

        private Dictionary<int, Dictionary<PacketType, SortedDictionary<uint, long>>> networkNumberGenerators =
            new Dictionary<int, Dictionary<PacketType, SortedDictionary<uint, long>>>();

        private long _seed;

        private byte[] byteBuffer = new byte[8];
        private long _longBuffer = 0;


        private NetworkRandomNumberGenerator randomGenerator;


        internal NetworkRandomRegistry(long seed)
        {
            _seed = seed;

            randomGenerator = new NetworkRandomNumberGenerator(seed);
        }

        public long GetRandomNumber(int clientid, PacketType packetType, uint packetId)
        {
            if(!clientToSecurity.ContainsKey(clientid))
            {
                GenerateSecurity(clientid, packetType);
            }



            //if (!clientToRNG.ContainsKey(clientid))
            //{
            //    clientToRNG.Add(clientid, new NetworkRandomNumberGenerator(_seed));
            //}

            //if (!networkNumberGenerators.ContainsKey(clientid))
            //{
            //    networkNumberGenerators.Add(clientid, new Dictionary<PacketType, SortedDictionary<uint, long>>());
            //}


            return GetFromRegistry(clientid, packetType, packetId);
        }

        private void GenerateSecurity(int clientid, PacketType packetType)
        {

            clientToSecurity.Add(clientid, new Dictionary<PacketType, NetworkMessageSecurity>());
            clientToSecurity[clientid].Add(packetType, new NetworkMessageSecurity());


        }

        private long GetFromRegistry(int clientId, PacketType packetType, uint packetId)
        {
            //if (!networkNumberGenerators[clientId].ContainsKey(packetType))
            //{
            //    networkNumberGenerators[clientId].Add(packetType, new SortedDictionary<uint, long>());
            //}

            //if (!networkNumberGenerators[clientId][packetType].ContainsKey(packetId))
            //{
            //    for (uint i = (uint)networkNumberGenerators[clientId][packetType].Count; i <= packetId; i++)
            //    {
            //        if (networkNumberGenerators[clientId][packetType].ContainsKey(i))
            //            continue;

            //        clientToRNG[clientId].GetBytes(byteBuffer);
            //        randResult = BitConverter.ToInt64(byteBuffer, 0);
            //        networkNumberGenerators[clientId][packetType].Add(i, randResult);
            //    }
            //}

            //return networkNumberGenerators[clientId][packetType][packetId];
        }
    }
}