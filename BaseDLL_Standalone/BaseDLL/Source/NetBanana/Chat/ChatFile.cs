using System;

namespace NetBanana.Chat
{
    internal sealed class ChatFile
    {
        private const int BASE64_GROUP_CHARACTERS = 4;
        private const int BASE64_MAX_PADDING = 2;
        private const char BASE64_PADDING = '=';

        private readonly int senderClientID;
        private readonly string senderName;
        private readonly int transferID;
        private readonly string fileName;
        private readonly int totalBytes;
        private readonly string[] chunks;
        private int receivedChunkCount;

        public int SenderClientID => senderClientID;
        public string SenderName => senderName;
        public int TransferID => transferID;
        public string FileName => fileName;
        public int TotalBytes => totalBytes;
        public int ChunkCount => chunks.Length;
        public int ReceivedChunkCount => receivedChunkCount;
        public bool IsComplete => receivedChunkCount == chunks.Length;

        public ChatFile(int senderClientID, string senderName, int transferID, string fileName, int totalBytes, int chunkCount)
        {
            this.senderClientID = senderClientID;
            this.senderName = senderName;
            this.transferID = transferID;
            this.fileName = fileName;
            this.totalBytes = totalBytes;
            chunks = new string[chunkCount];
        }

        public static bool IsValidBase64Chunk(string base64Chunk)
        {
            if (base64Chunk == null || base64Chunk.Length == 0 || base64Chunk.Length % BASE64_GROUP_CHARACTERS != 0)
                return false;

            int lastIndex = base64Chunk.Length - 1;

            if (base64Chunk[lastIndex - 1] == BASE64_PADDING && base64Chunk[lastIndex] != BASE64_PADDING)
                return false;

            for (int i = 0; i < base64Chunk.Length; i++)
            {
                char character = base64Chunk[i];
                bool isPadding = character == BASE64_PADDING && i >= base64Chunk.Length - BASE64_MAX_PADDING;
                bool isAlphabet = (character >= 'A' && character <= 'Z') || (character >= 'a' && character <= 'z') ||
                                  (character >= '0' && character <= '9') || character == '+' || character == '/';

                if (!isPadding && !isAlphabet)
                    return false;
            }

            return true;
        }

        public bool TryAddChunk(int chunkIndex, string base64Chunk)
        {
            if (chunkIndex < 0 || chunkIndex >= chunks.Length || chunks[chunkIndex] != null || !IsValidBase64Chunk(base64Chunk))
                return false;

            chunks[chunkIndex] = base64Chunk;
            receivedChunkCount++;
            return true;
        }

        public bool TryAssemble(out byte[] data)
        {
            data = new byte[totalBytes];
            int offset = 0;

            for (int i = 0; i < chunks.Length; i++)
            {
                byte[] chunkBytes = Convert.FromBase64String(chunks[i]);

                if (offset + chunkBytes.Length > totalBytes)
                    return false;

                Buffer.BlockCopy(chunkBytes, 0, data, offset, chunkBytes.Length);
                offset += chunkBytes.Length;
            }

            return offset == totalBytes;
        }
    }
}
