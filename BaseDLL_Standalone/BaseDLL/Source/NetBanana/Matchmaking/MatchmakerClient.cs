using System;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Factory;
using NetBanana.Handshake.Events;

namespace NetBanana.Matchmaking
{
    public sealed class MatchmakerClient : IService, IDisposable
    {
        public bool IsPersistance => false;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();

        private MatchmakerTicket ticket;
        private bool isSubscribed;

        public MatchmakerTicket Ticket => ticket;
        public bool HasTicket => ticket != null;
        public int Status => ticket == null ? TicketStatuses.WAITING : ticket.Status;

        public void Connect(NetworkStartSettings matchmakerSettings)
        {
            ticket = null;

            if (!isSubscribed)
            {
                EventBus.Subscribe<HandshakeAcceptedEvent>(OnHandshakeAccepted);
                isSubscribed = true;
            }

            NetworkService.StartClient(matchmakerSettings);
        }

        private void OnHandshakeAccepted(in HandshakeAcceptedEvent handshakeAcceptedEvent)
        {
            if (ticket != null)
                return;

            ticket = new MatchmakerTicket();
            NetworkFactory.RegisterOwnedModel(MatchmakerTicket.RootIDOf(handshakeAcceptedEvent.clientID), ticket, handshakeAcceptedEvent.clientID, true);
        }

        public void Dispose()
        {
            if (!isSubscribed)
                return;

            EventBus.UnSubscribe<HandshakeAcceptedEvent>(OnHandshakeAccepted);
            isSubscribed = false;
        }
    }
}
