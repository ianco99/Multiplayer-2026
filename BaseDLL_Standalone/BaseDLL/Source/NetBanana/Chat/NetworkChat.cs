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
    }
}
