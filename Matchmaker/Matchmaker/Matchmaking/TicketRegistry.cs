using System;
using System.Collections.Generic;
using ianco99.ToolBox.Services;
using NetBanana.Factory;
using NetBanana.Handshake;
using NetBanana.Matchmaking;

namespace Matchmaker.Matchmaking
{
    internal sealed class TicketRegistry : IService
    {
        public bool IsPersistance => false;

        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();

        private readonly Dictionary<int, HandshakeRequest> requestByConnectionID;
        private readonly Dictionary<int, MatchmakerTicket> ticketByClientID;
        private readonly Dictionary<int, string> nameByClientID;

        public TicketRegistry()
        {
            requestByConnectionID = new Dictionary<int, HandshakeRequest>();
            ticketByClientID = new Dictionary<int, MatchmakerTicket>();
            nameByClientID = new Dictionary<int, string>();
        }

        public void RememberRequest(HandshakeRequest request)
        {
            requestByConnectionID[request.ConnectionID] = request;
        }

        public MatchmakerTicket Create(int connectionID, int clientID, string clientName)
        {
            MatchmakerTicket ticket = new MatchmakerTicket();

            if (requestByConnectionID.TryGetValue(connectionID, out HandshakeRequest request))
            {
                ticket.SetRequest(request.Authority, request.Transport, (int)request.Purpose);
                requestByConnectionID.Remove(connectionID);
            }

            ticketByClientID[clientID] = ticket;
            nameByClientID[clientID] = clientName;
            NetworkFactory.RegisterOwnedModel(MatchmakerTicket.RootIDOf(clientID), ticket, clientID, true);
            return ticket;
        }

        public bool TryGet(int clientID, out MatchmakerTicket ticket) => ticketByClientID.TryGetValue(clientID, out ticket);

        public bool TryGetName(int clientID, out string clientName) => nameByClientID.TryGetValue(clientID, out clientName);

        public bool HasClientNamed(string clientName)
        {
            foreach (string connectedName in nameByClientID.Values)
            {
                if (string.Equals(connectedName, clientName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        public void Remove(int clientID)
        {
            if (!ticketByClientID.Remove(clientID))
                return;

            nameByClientID.Remove(clientID);
            NetworkFactory.UnregisterModel(MatchmakerTicket.RootIDOf(clientID));
        }

        public void ForgetConnection(int connectionID)
        {
            requestByConnectionID.Remove(connectionID);
        }
    }
}
