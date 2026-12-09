using System.IO;
using System.Text;
using NetBanana.Packets;

namespace NetBanana.Messages
{
    internal abstract class NetMessage
    {
        private const int NULL_STRING_LENGTH = -1;

        public abstract PacketType PacketType { get; }

        public byte[] Serialize()
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (BinaryWriter writer = new BinaryWriter(stream))
                {
                    Write(writer);
                }

                return stream.ToArray();
            }
        }

        public void LoadData(byte[] payload)
        {
            using (MemoryStream stream = new MemoryStream(payload))
            {
                using (BinaryReader reader = new BinaryReader(stream))
                {
                    Read(reader);
                }
            }
        }

        protected abstract void Write(BinaryWriter writer);
        protected abstract void Read(BinaryReader reader);

        protected static void WriteNullableString(BinaryWriter writer, string value)
        {
            if (value == null)
            {
                writer.Write(NULL_STRING_LENGTH);
                return;
            }

            byte[] bytes = Encoding.UTF8.GetBytes(value);
            writer.Write(bytes.Length);
            writer.Write(bytes);
        }

        protected static string ReadNullableString(BinaryReader reader)
        {
            int length = reader.ReadInt32();

            if (length == NULL_STRING_LENGTH)
                return null;

            return Encoding.UTF8.GetString(reader.ReadBytes(length));
        }
    }
}
