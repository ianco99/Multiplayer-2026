using System.Collections.Generic;

namespace NetBanana.BaseDLL
{
    public class PacketRegistry<TKey1, TKey2, TKey3, TValue>
    {
        private Dictionary<TKey1, Dictionary<TKey2, Dictionary<TKey3, TValue>>> _registry = new Dictionary<TKey1, Dictionary<TKey2, Dictionary<TKey3, TValue>>>();

        public void Add(TKey1 key1, TKey2 key2, TKey3 key3, TValue value)
        {
            if (!_registry.ContainsKey(key1))
            {
                _registry.Add(key1, new Dictionary<TKey2, Dictionary<TKey3, TValue>>());
            }

            if (!_registry[key1].ContainsKey(key2))
            {
                _registry[key1].Add(key2, new Dictionary<TKey3, TValue>());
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

        public bool Contains(TKey1 key1, TKey2 key2, TKey3 key3)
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

        public bool ContainsKey1(TKey1 key1)
        {
            return _registry.ContainsKey(key1);
        }

        public bool ContainsKey2(TKey1 key1, TKey2 key2)
        {
            if (_registry.ContainsKey(key1))
            {
                return _registry[key1].ContainsKey(key2);
            }
            return false;
        }

        public TValue Get(TKey1 key1, TKey2 key2, TKey3 key3)
        {
            if (Contains(key1, key2, key3))
            {
                return _registry[key1][key2][key3];
            }
            return default;
        }

        public void Remove(TKey1 key1, TKey2 key2, TKey3 key3)
        {
            if (Contains(key1, key2, key3))
            {
                _registry[key1][key2].Remove(key3);
            }
        }
    }
}
