using System.Collections.Generic;
using System.Security.Cryptography;
using ianco99.ToolBox.Services;
using NetBanana.Packets;

namespace NetBanana.Security
{
    internal sealed class NetworkRandomRegistry : IService
    {
        private const int STREAM_SHIFT = 1;
        private const int PACKET_ID_SHIFT = 3;
        private const int SEED_BYTES = 8;

        public bool IsPersistance => false;

        private readonly Dictionary<int, ConnectionCipher> cipherByConnectionID;
        private readonly RandomNumberGenerator seedGenerator;

        public NetworkRandomRegistry()
        {
            cipherByConnectionID = new Dictionary<int, ConnectionCipher>();
            seedGenerator = RandomNumberGenerator.Create();
        }

        public long CreateConnectionSeed()
        {
            byte[] seedBytes = new byte[SEED_BYTES];
            seedGenerator.GetBytes(seedBytes);
            return System.BitConverter.ToInt64(seedBytes, 0);
        }

        public void Configure(int connectionID, long seed)
        {
            Remove(connectionID);

            NetworkRandomNumberGenerator keyGenerator = new NetworkRandomNumberGenerator(seed);
            Aes aes = Aes.Create();
            aes.Key = keyGenerator.GetKey();
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            cipherByConnectionID.Add(connectionID, new ConnectionCipher(seed, aes));
        }

        public bool IsConfigured(int connectionID) => cipherByConnectionID.ContainsKey(connectionID);

        public byte[] Encrypt(int connectionID, bool isFromServer, DeliveryStream stream, uint packetID, byte[] payload)
        {
            ConnectionCipher cipher = cipherByConnectionID[connectionID];
            byte[] iv = DeriveIV(cipher.seed, isFromServer, stream, packetID);

            using (ICryptoTransform encryptor = cipher.aes.CreateEncryptor(cipher.aes.Key, iv))
            {
                return encryptor.TransformFinalBlock(payload, 0, payload.Length);
            }
        }

        public bool TryDecrypt(int connectionID, bool isFromServer, DeliveryStream stream, uint packetID, byte[] payload, out byte[] plainPayload)
        {
            plainPayload = null;

            if (!cipherByConnectionID.TryGetValue(connectionID, out ConnectionCipher cipher))
                return false;

            byte[] iv = DeriveIV(cipher.seed, isFromServer, stream, packetID);

            try
            {
                using (ICryptoTransform decryptor = cipher.aes.CreateDecryptor(cipher.aes.Key, iv))
                {
                    plainPayload = decryptor.TransformFinalBlock(payload, 0, payload.Length);
                }
            }
            catch (CryptographicException)
            {
                return false;
            }

            return true;
        }

        public void Remove(int connectionID)
        {
            if (!cipherByConnectionID.TryGetValue(connectionID, out ConnectionCipher cipher))
                return;

            cipher.aes.Dispose();
            cipherByConnectionID.Remove(connectionID);
        }

        public void Clear()
        {
            foreach (ConnectionCipher cipher in cipherByConnectionID.Values)
            {
                cipher.aes.Dispose();
            }

            cipherByConnectionID.Clear();
        }

        private static byte[] DeriveIV(long seed, bool isFromServer, DeliveryStream stream, uint packetID)
        {
            long directionBits = isFromServer ? 1L : 0L;
            long streamBits = (long)stream << STREAM_SHIFT;
            long packetBits = (long)packetID << PACKET_ID_SHIFT;
            //TODO: Preguntarle a Lean 
            //Ahora genero un IV nuevo por paquete, usando la seed y otras mascaras. Esto resuelve el problema de IV tracking
            //frente a packet loss
            NetworkRandomNumberGenerator ivGenerator = new NetworkRandomNumberGenerator(seed ^ directionBits ^ streamBits ^ packetBits);
            return ivGenerator.GetIV();
        }

        private readonly struct ConnectionCipher
        {
            public readonly long seed;
            public readonly Aes aes;

            public ConnectionCipher(long seed, Aes aes)
            {
                this.seed = seed;
                this.aes = aes;
            }
        }
    }
}
