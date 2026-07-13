using System.Collections.Generic;

namespace NetBanana.Packets
{
    /// <summary>
    /// Registry for various packet metadatas
    /// Takes packetdata per packet id, per packet type, per client.
    /// </summary>
    public class PacketRegistry
    {
        //<ClientId, <PacketType;<packetId;Data>>>
        private Dictionary<int, Dictionary<PacketType, Dictionary<uint, NetworkPacket>>> _registry = new Dictionary<int, Dictionary<PacketType, Dictionary<uint, NetworkPacket>>>();

        public void Add(int key1, PacketType key2, uint key3, NetworkPacket value)
        {
            if (!_registry.ContainsKey(key1))
            {
                _registry.Add(key1, new Dictionary<PacketType, Dictionary<uint, NetworkPacket>>());
            }

            if (!_registry[key1].ContainsKey(key2))
            {
                _registry[key1].Add(key2, new Dictionary<uint, NetworkPacket>());
            }

            if (!_registry[key1][key2].ContainsKey(key3))
            {
                _registry[key1][key2].Add(key3, value);
            }
            else
            {
                _registry[key1][key2][key3] = value;
            }
        }

        public bool Contains(int key1, PacketType key2, uint key3)
        {
            if (_registry.ContainsKey(key1))
            {
                if (_registry[key1].ContainsKey(key2))
                {
                    if (_registry[key1][key2].ContainsKey(key3))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public bool ContainsKey1(int key1)
        {
            return _registry.ContainsKey(key1);
        }

        public bool ContainsKey2(int key1, PacketType key2)
        {
            if (_registry.ContainsKey(key1))
            {
                return _registry[key1].ContainsKey(key2);
            }
            return false;
        }

        public NetworkPacket Get(int key1, PacketType key2, uint key3)
        {
            if (Contains(key1, key2, key3))
            {
                return _registry[key1][key2][key3];
            }
            return default;
        }

        public void Remove(int key1, PacketType key2, uint key3)
        {
            if (Contains(key1, key2, key3))
            {
                _registry[key1][key2].Remove(key3);
            }
        }
    }
}
