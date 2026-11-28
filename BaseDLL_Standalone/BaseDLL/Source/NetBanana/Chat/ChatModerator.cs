using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Authority;
using NetBanana.Chat.Events;
using NetBanana.Connections;
using NetBanana.Disconnects;
using NetBanana.Logs;

namespace NetBanana.Chat
{
    public sealed class ChatModerator : IService
    {
        public bool IsPersistance => false;

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkAuthority NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthority>();
        private PeerRegistry PeerRegistry => ServiceProvider.Instance.GetService<PeerRegistry>();
        private BanRegistry BanRegistry => ServiceProvider.Instance.GetService<BanRegistry>();
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private readonly BannedTermsFilter bannedTermsFilter;
        private NetworkChat chat;

        public BannedTermsFilter BannedTermsFilter => bannedTermsFilter;

        public ChatModerator()
        {
            bannedTermsFilter = new BannedTermsFilter();
        }

        public void Bind(NetworkChat chat)
        {
            this.chat = chat;
        }

        public void OnSubmitted(string text)
        {
            int senderClientID = NetworkAuthority.InvokingClientID;
            string senderName = NameOf(senderClientID);

            if (string.IsNullOrWhiteSpace(text))
                return;

            if (bannedTermsFilter.TryFindBannedTerm(text, out string bannedTerm))
            {
                BanRegistry.Ban(senderName, $"used banned term '{bannedTerm}'");
                EventBus.Raise<ClientBannedEvent>(senderClientID, senderName, bannedTerm);
                NetBananaConsole.Warning($"Chat message from {senderName} contained '{bannedTerm}': kicked and banned");
                NetworkService.Kick(senderClientID, DisconnectReason.Banned, $"You were banned for using the term '{bannedTerm}'");
                return;
            }

            chat.Publish(senderClientID, senderName, text);
        }

        public bool TryApproveFileName(string fileName)
        {
            return !bannedTermsFilter.TryFindBannedTerm(fileName, out string ignoredTerm);
        }

        public string NameOf(int clientID)
        {
            if (clientID == Peer.SERVER_CLIENT_ID)
                return "Server";

            return PeerRegistry.TryGetByClient(clientID, out Peer peer) ? peer.Name : $"Client {clientID}";
        }
    }
}
