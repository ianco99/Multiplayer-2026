using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Chat.Events;
using NetBanana.Logs;

namespace NetBanana.Chat
{
    public sealed class ChatFileStore : IService
    {
        public bool IsPersistance => false;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private readonly Dictionary<(int senderClientID, int transferID), ChatFile> fileByTransfer;
        private readonly Dictionary<(int senderClientID, int transferID), byte[]> dataByTransfer;

        public ChatFileStore()
        {
            fileByTransfer = new Dictionary<(int senderClientID, int transferID), ChatFile>();
            dataByTransfer = new Dictionary<(int senderClientID, int transferID), byte[]>();
        }

        public void Begin(int senderClientID, string senderName, int transferID, string fileName, int totalBytes, int chunkCount)
        {
            fileByTransfer[(senderClientID, transferID)] = new ChatFile(senderClientID, senderName, transferID, fileName, totalBytes, chunkCount);
        }

        public void AddChunk(int senderClientID, int transferID, int chunkIndex, string base64Chunk)
        {
            if (!fileByTransfer.TryGetValue((senderClientID, transferID), out ChatFile file) || !file.TryAddChunk(chunkIndex, base64Chunk) || !file.IsComplete)
                return;

            if (!file.TryAssemble(out byte[] data))
            {
                NetBananaConsole.Warning($"File {file.FileName} from {file.SenderName} did not add up to {file.TotalBytes} bytes");
                return;
            }

            dataByTransfer[(senderClientID, transferID)] = data;
            EventBus.Raise<ChatFilePublishedEvent>(senderClientID, file.SenderName, transferID, file.FileName);
        }

        internal bool TryGetProgress(int senderClientID, int transferID, out ChatFile file) => fileByTransfer.TryGetValue((senderClientID, transferID), out file);

        public bool TryGetData(int senderClientID, int transferID, out byte[] data) => dataByTransfer.TryGetValue((senderClientID, transferID), out data);

        public void Clear()
        {
            fileByTransfer.Clear();
            dataByTransfer.Clear();
        }
    }
}
