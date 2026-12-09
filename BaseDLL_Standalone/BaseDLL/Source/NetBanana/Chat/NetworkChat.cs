using System.Runtime.CompilerServices;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Chat.Events;
using NetBanana.Packets;
using NetBanana.Sync;

namespace NetBanana.Chat
{
    public sealed class NetworkChat
    {
        private ChatModerator ChatModerator => ServiceProvider.Instance.GetService<ChatModerator>();
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private ChatFileStore ChatFileStore => ServiceProvider.Instance.GetService<ChatFileStore>();

        [RPC(0, RPCTarget.Authority, PacketMetadata.ImportantSortable)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void Submit(string text)
        {
            ChatModerator.OnSubmitted(text);
        }

        [RPC(1, RPCTarget.Everyone, PacketMetadata.ImportantSortable)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void Publish(int senderClientID, string senderName, string text)
        {
            EventBus.Raise<ChatMessagePublishedEvent>(senderClientID, senderName, text);
        }

        [RPC(2, RPCTarget.Authority, PacketMetadata.ImportantSortable)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void SubmitFile(int transferID, string fileName, int totalBytes, int chunkCount)
        {
            ChatModerator.OnFileSubmitted(transferID, fileName, totalBytes, chunkCount);
        }

        [RPC(3, RPCTarget.Authority, PacketMetadata.ImportantSortable)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void SubmitFileChunk(int transferID, int chunkIndex, string base64Chunk)
        {
            ChatModerator.OnFileChunkSubmitted(transferID, chunkIndex, base64Chunk);
        }

        [RPC(4, RPCTarget.Everyone, PacketMetadata.ImportantSortable)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void PublishFile(int senderClientID, string senderName, int transferID, string fileName, int totalBytes, int chunkCount)
        {
            ChatFileStore.Begin(senderClientID, senderName, transferID, fileName, totalBytes, chunkCount);
        }

        [RPC(5, RPCTarget.Everyone, PacketMetadata.ImportantSortable)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void PublishFileChunk(int senderClientID, int transferID, int chunkIndex, string base64Chunk)
        {
            ChatFileStore.AddChunk(senderClientID, transferID, chunkIndex, base64Chunk);
        }
    }
}
