using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Authority;
using NetBanana.Matchmaking.Events;
using NetBanana.Packets;
using NetBanana.RPC;
using NetBanana.Sync;

namespace NetBanana.Matchmaking
{
    public sealed class MatchmakerTicket
    {
        public const uint FIRST_TICKET_ROOT_ID = 100000;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkAuthority NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthority>();

        [Net(0, PacketMetadata.ImportantSortable)] private int authority;
        [Net(1, PacketMetadata.ImportantSortable)] private int transport;
        [Net(2, PacketMetadata.ImportantSortable)] private int purpose;
        [Net(3, PacketMetadata.ImportantSortable)] private string message = string.Empty;
        [Net(4, PacketMetadata.ImportantSortable)] private int queuedPlayers;
        [Net(5, PacketMetadata.ImportantSortable)] private string serverAddress = string.Empty;
        [Net(6, PacketMetadata.ImportantSortable)] private int serverPort;
        [Net(7, PacketMetadata.ImportantSortable)] private int serverTransport;
        [Net(8, PacketMetadata.ImportantSortable)] private int matchID;
        [Net(9, PacketMetadata.ImportantSortable)] private string mapID = string.Empty;
        [Net(10, PacketMetadata.ImportantSortable)] private List<RunningMatchInfo> runningMatches = new List<RunningMatchInfo>();
        [Net(11, PacketMetadata.ImportantSortable)] private int runningMatchesRevision;
        [Net(20, PacketMetadata.ImportantSortable)] private int status;

        public NetworkAuthorityMode Authority => (NetworkAuthorityMode)authority;
        public int Transport => transport;
        public int Purpose => purpose;
        public string Message => message;
        public int QueuedPlayers => queuedPlayers;
        public string ServerAddress => serverAddress;
        public int ServerPort => serverPort;
        public int ServerTransport => serverTransport;
        public int MatchID => matchID;
        public string MapID => mapID;
        public IReadOnlyList<RunningMatchInfo> RunningMatches => runningMatches;
        public int RunningMatchesRevision => runningMatchesRevision;
        public int Status => status;

        public static uint RootIDOf(int clientID) => FIRST_TICKET_ROOT_ID + (uint)clientID;

        public void SetRequest(NetworkAuthorityMode authority, int transport, int purpose)
        {
            this.authority = (int)authority;
            this.transport = transport;
            this.purpose = purpose;
        }

        public void SetQueued(int queuedPlayers)
        {
            this.queuedPlayers = queuedPlayers;
            message = "Waiting for an opponent";
            status = TicketStatuses.QUEUED;
        }

        public void SetMatchFound(string serverAddress, int serverPort, int serverTransport, int matchID, string mapID, int purpose)
        {
            this.serverAddress = serverAddress;
            this.serverPort = serverPort;
            this.serverTransport = serverTransport;
            this.matchID = matchID;
            this.mapID = mapID;
            this.purpose = purpose;
            message = "Match found";
            status = TicketStatuses.MATCH_FOUND;
        }

        public void SetRejected(string reason)
        {
            message = reason;
            status = TicketStatuses.REJECTED;
        }

        public void SetRunningMatches(List<RunningMatchInfo> matches)
        {
            runningMatches.Clear();

            for (int i = 0; i < matches.Count; i++)
            {
                runningMatches.Add(matches[i]);
            }

            runningMatchesRevision++;
            status = TicketStatuses.BROWSING;
        }

        [RPC(0, RPCTarget.Authority)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void RequestRunningMatches()
        {
            EventBus.Raise<RunningMatchesRequestedEvent>(NetworkAuthority.InvokingClientID);
        }

        [RPC(1, RPCTarget.Authority)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void RequestSpectate(int requestedMatchID)
        {
            EventBus.Raise<SpectateRequestedEvent>(NetworkAuthority.InvokingClientID, requestedMatchID);
        }
    }
}
