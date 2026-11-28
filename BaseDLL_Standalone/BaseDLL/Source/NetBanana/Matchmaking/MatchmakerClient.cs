using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Factory;
using NetBanana.Chat;
using NetBanana.Handshake.Events;
using NetBanana.Matchmaking.Events;

namespace NetBanana.Matchmaking
{
    public sealed class MatchmakerClient : IService, IDisposable
    {
        private const int MATCHMAKER_SENDER_ID = -1;
        private const string STORED_REPLAY_NAME_FORMAT = "replay_{0}.nbreplay";

        public bool IsPersistance => false;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();

        private readonly Dictionary<int, ChatFile> downloadByReplayID = new Dictionary<int, ChatFile>();
        private readonly Dictionary<int, byte[]> replayDataByID = new Dictionary<int, byte[]>();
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
                EventBus.Subscribe<StoredReplayChunkReceivedEvent>(OnStoredReplayChunkReceived);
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

        public bool TryGetStoredReplay(int replayID, out byte[] data) => replayDataByID.TryGetValue(replayID, out data);

        private void OnStoredReplayChunkReceived(in StoredReplayChunkReceivedEvent storedReplayChunkReceivedEvent)
        {
            int replayID = storedReplayChunkReceivedEvent.replayID;

            if (!downloadByReplayID.TryGetValue(replayID, out ChatFile download))
            {
                download = new ChatFile(MATCHMAKER_SENDER_ID, string.Empty, replayID, string.Format(STORED_REPLAY_NAME_FORMAT, replayID),
                    storedReplayChunkReceivedEvent.totalBytes, storedReplayChunkReceivedEvent.chunkCount);
                downloadByReplayID.Add(replayID, download);
            }

            if (!download.TryAddChunk(storedReplayChunkReceivedEvent.chunkIndex, storedReplayChunkReceivedEvent.base64Chunk) || !download.IsComplete)
                return;

            downloadByReplayID.Remove(replayID);

            if (!download.TryAssemble(out byte[] data))
                return;

            replayDataByID[replayID] = data;
            EventBus.Raise<StoredReplayDownloadedEvent>(replayID);
        }

        public void Dispose()
        {
            if (!isSubscribed)
                return;

            EventBus.UnSubscribe<HandshakeAcceptedEvent>(OnHandshakeAccepted);
            EventBus.UnSubscribe<StoredReplayChunkReceivedEvent>(OnStoredReplayChunkReceived);
            isSubscribed = false;
        }
    }
}
