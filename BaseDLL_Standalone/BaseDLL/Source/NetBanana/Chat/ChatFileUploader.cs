using System;
using System.Collections.Generic;
using ianco99.ToolBox.Services;
using NetBanana.Logs;

namespace NetBanana.Chat
{
    public sealed class ChatFileUploader : IService
    {
        public bool IsPersistance => false;

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        private readonly Queue<PendingChunk> pendingChunks;
        private int nextTransferID;

        public int PendingChunkCount => pendingChunks.Count;

        public ChatFileUploader()
        {
            pendingChunks = new Queue<PendingChunk>();
        }

        public bool Upload(string fileName, byte[] data)
        {
            NetworkSettings settings = NetworkService.Settings;

            if (data.Length == 0 || data.Length > settings.MaxChatFileBytes)
            {
                NetBananaConsole.Warning($"{fileName} is {data.Length} bytes; files must be between 1 and {settings.MaxChatFileBytes} bytes");
                return false;
            }

            int transferID = nextTransferID;
            nextTransferID++;
            int chunkBytes = settings.ChatChunkBytes;
            int chunkCount = (int)Math.Ceiling(data.Length / (double)chunkBytes);
            NetworkService.Chat.SubmitFile(transferID, fileName, data.Length, chunkCount);

            for (int chunkIndex = 0; chunkIndex < chunkCount; chunkIndex++)
            {
                int offset = chunkIndex * chunkBytes;
                int length = Math.Min(chunkBytes, data.Length - offset);
                pendingChunks.Enqueue(new PendingChunk(transferID, chunkIndex, Convert.ToBase64String(data, offset, length)));
            }

            return true;
        }

        public void Tick()
        {
            if (!NetworkService.IsRunning)
            {
                pendingChunks.Clear();
                return;
            }

            int chunksPerTick = NetworkService.Settings.ChatChunksPerTick;

            for (int i = 0; i < chunksPerTick && pendingChunks.Count > 0; i++)
            {
                PendingChunk chunk = pendingChunks.Dequeue();
                NetworkService.Chat.SubmitFileChunk(chunk.transferID, chunk.chunkIndex, chunk.base64Chunk);
            }
        }

        private readonly struct PendingChunk
        {
            public readonly int transferID;
            public readonly int chunkIndex;
            public readonly string base64Chunk;

            public PendingChunk(int transferID, int chunkIndex, string base64Chunk)
            {
                this.transferID = transferID;
                this.chunkIndex = chunkIndex;
                this.base64Chunk = base64Chunk;
            }
        }
    }
}
