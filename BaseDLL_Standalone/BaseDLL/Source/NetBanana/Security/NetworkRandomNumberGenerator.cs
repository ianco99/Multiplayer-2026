using System;
using System.Security.Cryptography;

namespace NetBanana.Security
{
    internal sealed class NetworkRandomNumberGenerator : RandomNumberGenerator
    {
        private const long MULTIPLIER = 1103515245;
        private const long INCREMENT = 12345;
        private const long MODULUS = 2147483648;
        private const int CHAOTIC_BITS_SHIFT = 16;
        private const int KEY_SIZE = 32;
        private const int IV_SIZE = 16;

        private long currentState;

        public NetworkRandomNumberGenerator(long seed)
        {
            currentState = seed & (MODULUS - 1);
        }

        public long GetLong(byte[] buffer)
        {
            GetBytes(buffer);
            return BitConverter.ToInt64(buffer, 0);
        }

        public override void GetBytes(byte[] data)
        {
            for (int i = 0; i < data.Length; i++)
            {
                currentState = (MULTIPLIER * currentState + INCREMENT) % MODULUS;
                data[i] = (byte)(currentState >> CHAOTIC_BITS_SHIFT);
            }
        }

        public byte[] GetKey()
        {
            byte[] key = new byte[KEY_SIZE];
            GetBytes(key);
            return key;
        }

        public byte[] GetIV()
        {
            byte[] iv = new byte[IV_SIZE];
            GetBytes(iv);
            return iv;
        }
    }
}
