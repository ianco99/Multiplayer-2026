using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Authority;
using NetBanana.Connections;
using NetBanana.Connections.Events;
using NetBanana.Disconnects;
using NetBanana.Factory;
using NetBanana.Handshake;
using NetBanana.Logs;
using NetBanana.Replay;
using NetBanana.Session.Events;
using NetBanana.Sync;

namespace NetBanana.Session
{
    public sealed class SessionController : IService, IDisposable
    {
        private const int DEFAULT_EXPECTED_PLAYERS = 2;
        private const float DEFAULT_MATCH_END_GRACE_SECONDS = 15f;

        public bool IsPersistance => false;

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkAuthority NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthority>();
        private SnapshotTaker SnapshotTaker => ServiceProvider.Instance.GetService<SnapshotTaker>();
        private PeerRegistry PeerRegistry => ServiceProvider.Instance.GetService<PeerRegistry>();
        private ReplayRecorder ReplayRecorder => ServiceProvider.Instance.GetService<ReplayRecorder>();
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private readonly List<string> expectedPlayerNames;
        private readonly List<Peer> peersBuffer;
        private readonly Queue<int> queuedFullStateRequests;
        private readonly List<int> pendingStateSenders;
        private NetworkSession session;
        private int expectedPlayerCount;
        private float reconnectWindowSeconds;
        private float matchEndGraceSeconds;
        private float pauseSecondsLeft;
        private float endGraceSecondsLeft;
        private bool hasRaisedFinished;
        private int lastHandledFullStateRequest;
        private bool isSubscribed;
        private bool isConfigured;
        private bool isAwaitingRestore;

        public NetworkSession Session => session;
        public IReadOnlyList<string> ExpectedPlayerNames => expectedPlayerNames;
        public float ReconnectWindowSeconds => reconnectWindowSeconds;
        public bool IsConfigured => isConfigured;

        public SessionController()
        {
            expectedPlayerNames = new List<string>();
            peersBuffer = new List<Peer>();
            queuedFullStateRequests = new Queue<int>();
            pendingStateSenders = new List<int>();
            expectedPlayerCount = DEFAULT_EXPECTED_PLAYERS;
            matchEndGraceSeconds = DEFAULT_MATCH_END_GRACE_SECONDS;
            lastHandledFullStateRequest = NetworkSession.NO_CLIENT;
        }

        public void Bind(NetworkSession session)
        {
            this.session = session;

            if (isSubscribed)
                return;

            EventBus.Subscribe<PeerAdmittedEvent>(OnPeerAdmitted);
            EventBus.Subscribe<PeerDisconnectedEvent>(OnPeerDisconnected);
            isSubscribed = true;
        }

        public void Configure(int expectedPlayerCount, IReadOnlyList<string> expectedNames, float reconnectWindowSeconds, float matchEndGraceSeconds, string mapID)
        {
            this.expectedPlayerCount = expectedPlayerCount;
            this.reconnectWindowSeconds = reconnectWindowSeconds;
            this.matchEndGraceSeconds = matchEndGraceSeconds;
            isConfigured = true;
            expectedPlayerNames.Clear();

            for (int i = 0; i < expectedNames.Count; i++)
            {
                expectedPlayerNames.Add(expectedNames[i]);
            }

            session.SetMapID(mapID);
        }

        public void ExpectRestore()
        {
            isAwaitingRestore = true;
            NetworkAuthority.SetRestoringClient(NetworkAuthority.LocalClientID);
        }

        public void Tick(float deltaTime)
        {
            if (session == null || !NetworkService.IsRunning)
                return;

            if (!NetworkAuthority.IsServer)
            {
                TickClient();
                return;
            }

            if (!isConfigured)
                return;

            if (session.Phase == SessionPhases.PAUSED && session.RestoringClientID == NetworkSession.NO_CLIENT && session.PausedForClientID != NetworkSession.NO_CLIENT)
            {
                pauseSecondsLeft -= deltaTime;
                session.SetPause(session.PausedForClientID, (int)Math.Ceiling(Math.Max(pauseSecondsLeft, 0f)));

                if (pauseSecondsLeft <= 0f)
                    EndWithRemainingWinner(session.PausedForClientID, SessionEndReasons.RECONNECT_EXPIRED);
            }

            if (session.Phase != SessionPhases.ENDED || hasRaisedFinished)
                return;

            endGraceSecondsLeft -= deltaTime;

            if (endGraceSecondsLeft > 0f)
                return;

            hasRaisedFinished = true;
            ReplayRecorder.Stop();
            EventBus.Raise<MatchFinishedEvent>();
        }

        public void OnWinnerDeclared(int winnerClientID, int reason)
        {
            if (session.Phase != SessionPhases.PLAYING)
                return;

            int invokingClientID = NetworkAuthority.InvokingClientID;
            bool isFromServer = invokingClientID == Peer.SERVER_CLIENT_ID;

            if (!isFromServer && invokingClientID == winnerClientID)
            {
                NetBananaConsole.Warning($"Client {invokingClientID} tried to declare itself winner; only the loser can concede");
                return;
            }

            End(winnerClientID, reason);
        }

        public void OnForfeit()
        {
            if (session.Phase != SessionPhases.PLAYING && session.Phase != SessionPhases.PAUSED)
                return;

            EndWithRemainingWinner(NetworkAuthority.InvokingClientID, SessionEndReasons.OPPONENT_LEFT);
        }

        public void OnStateSent(int requesterClientID)
        {
            int senderClientID = NetworkAuthority.InvokingClientID;

            if (session.FullStateRequestedForClientID != requesterClientID || !pendingStateSenders.Remove(senderClientID))
            {
                NetBananaConsole.Warning($"Client {senderClientID} confirmed a state nobody asked it for (client {requesterClientID})");
                return;
            }

            if (pendingStateSenders.Count == 0)
                CompleteFullStateRequest();
        }

        public void Dispose()
        {
            if (!isSubscribed)
                return;

            EventBus.UnSubscribe<PeerAdmittedEvent>(OnPeerAdmitted);
            EventBus.UnSubscribe<PeerDisconnectedEvent>(OnPeerDisconnected);
            isSubscribed = false;
        }

        private void OnPeerAdmitted(in PeerAdmittedEvent peerAdmittedEvent)
        {
            if (session == null || !NetworkAuthority.IsServer || !isConfigured)
                return;

            int clientID = peerAdmittedEvent.clientID;
            session.SetPeer(new SessionPeer(clientID, peerAdmittedEvent.name, peerAdmittedEvent.role, true));

            if (peerAdmittedEvent.purpose == (int)HandshakePurpose.Reconnect && session.Phase == SessionPhases.PAUSED && session.PausedForClientID == clientID)
            {
                Resume(clientID);
                return;
            }

            if (peerAdmittedEvent.role == (int)PeerRole.Spectator)
            {
                SendFullStateTo(clientID);
                return;
            }

            SendServerStateTo(clientID);

            if (session.Phase == SessionPhases.WAITING_FOR_PLAYERS && session.CountConnected(PeerRole.Player) >= expectedPlayerCount)
                StartMatch();
        }

        private void OnPeerDisconnected(in PeerDisconnectedEvent peerDisconnectedEvent)
        {
            if (session == null || !NetworkAuthority.IsServer || !isConfigured || !peerDisconnectedEvent.wasAdmitted)
                return;

            int clientID = peerDisconnectedEvent.clientID;

            if (!session.TryGetPeer(clientID, out SessionPeer peer))
                return;

            peer.isConnected = false;
            session.SetPeer(peer);

            if (peer.role != (int)PeerRole.Player)
                return;

            DisconnectReason reason = (DisconnectReason)peerDisconnectedEvent.reason;

            if (session.RestoringClientID != NetworkSession.NO_CLIENT)
            {
                InterruptRestore(clientID, reason);
                return;
            }

            ForgetStateSender(clientID);

            if (session.Phase != SessionPhases.PLAYING)
                return;

            if (NetworkService.IsAbrupt(reason) && reconnectWindowSeconds > 0f)
            {
                Pause(clientID);
                return;
            }

            EndWithRemainingWinner(clientID, EndReasonOf(reason));
        }

        private void InterruptRestore(int clientID, DisconnectReason reason)
        {
            bool isReturningClient = session.RestoringClientID == clientID;
            ClearRestore();
            ClearFullStateRequests();

            if (isReturningClient && NetworkService.IsAbrupt(reason))
            {
                Pause(clientID);
                return;
            }

            EndWithRemainingWinner(clientID, EndReasonOf(reason));
        }

        private int EndReasonOf(DisconnectReason reason)
        {
            if (reason == DisconnectReason.Banned)
                return SessionEndReasons.OPPONENT_BANNED;

            return NetworkService.IsAbrupt(reason) ? SessionEndReasons.OPPONENT_TIMED_OUT : SessionEndReasons.OPPONENT_LEFT;
        }

        private void StartMatch()
        {
            int matchSeed = Environment.TickCount;
            session.SetMatchSeed(matchSeed);
            session.SetPhase(SessionPhases.PLAYING);
            NetBananaConsole.Log($"Match started (seed {matchSeed})");
            EventBus.Raise<MatchStartedEvent>(matchSeed);
        }

        private void Pause(int clientID)
        {
            pauseSecondsLeft = reconnectWindowSeconds;
            session.SetPhase(SessionPhases.PAUSED);
            session.SetPause(clientID, (int)Math.Ceiling(reconnectWindowSeconds));
            NetBananaConsole.Log($"Match paused: client {clientID} has {reconnectWindowSeconds} s to reconnect");
            EventBus.Raise<MatchPausedEvent>(clientID, (int)reconnectWindowSeconds);
        }

        private void Resume(int clientID)
        {
            session.SetPause(NetworkSession.NO_CLIENT, 0);

            if (session.CountConnected(PeerRole.Player) < expectedPlayerCount)
            {
                SendFullStateTo(clientID);
                End(clientID, SessionEndReasons.OPPONENT_LEFT);
                return;
            }

            if (NetworkAuthority.Mode == NetworkAuthorityMode.ServerAuthoritative)
            {
                SendFullStateTo(clientID);
                session.SetPhase(SessionPhases.PLAYING);
                EventBus.Raise<MatchResumedEvent>(clientID);
                NetBananaConsole.Log($"Client {clientID} reconnected, match resumed");
                return;
            }

            session.SetRestoringClient(clientID);
            NetworkAuthority.SetRestoringClient(clientID);
            SendFullStateTo(clientID);
            NetBananaConsole.Log($"Client {clientID} reconnected, waiting for the remaining client to send the state");
        }

        private void SendServerStateTo(int clientID)
        {
            if (PeerRegistry.TryGetByClient(clientID, out Peer peer))
                SnapshotTaker.PushFullStateOfAll(peer);
        }

        private void SendFullStateTo(int clientID)
        {
            SendServerStateTo(clientID);

            if (NetworkAuthority.Mode != NetworkAuthorityMode.ClientAuthoritative)
                return;

            queuedFullStateRequests.Enqueue(clientID);
            StartNextFullStateRequest();
        }

        private void StartNextFullStateRequest()
        {
            while (session.FullStateRequestedForClientID == NetworkSession.NO_CLIENT && queuedFullStateRequests.Count > 0)
            {
                int requesterClientID = queuedFullStateRequests.Dequeue();
                CollectStateSenders(requesterClientID);

                if (pendingStateSenders.Count > 0)
                    session.SetFullStateRequest(requesterClientID);
            }
        }

        private void CollectStateSenders(int requesterClientID)
        {
            pendingStateSenders.Clear();
            IReadOnlyList<SessionPeer> peers = session.Peers;

            for (int i = 0; i < peers.Count; i++)
            {
                bool isSender = peers[i].isConnected && peers[i].role == (int)PeerRole.Player;

                if (isSender && peers[i].clientID != requesterClientID && peers[i].clientID != session.RestoringClientID)
                    pendingStateSenders.Add(peers[i].clientID);
            }
        }

        private void ForgetStateSender(int clientID)
        {
            if (pendingStateSenders.Remove(clientID) && pendingStateSenders.Count == 0)
                CompleteFullStateRequest();
        }

        private void CompleteFullStateRequest()
        {
            int requesterClientID = session.FullStateRequestedForClientID;
            session.SetFullStateRequest(NetworkSession.NO_CLIENT);

            if (session.RestoringClientID == requesterClientID)
            {
                ClearRestore();
                session.SetPhase(SessionPhases.PLAYING);
                EventBus.Raise<MatchResumedEvent>(requesterClientID);
                NetBananaConsole.Log($"Client {requesterClientID} restored, match resumed");
            }

            StartNextFullStateRequest();
        }

        private void ClearRestore()
        {
            session.SetRestoringClient(NetworkSession.NO_CLIENT);
            NetworkAuthority.SetRestoringClient(NetworkAuthority.NO_CLIENT_ID);
        }

        private void ClearFullStateRequests()
        {
            queuedFullStateRequests.Clear();
            pendingStateSenders.Clear();
            session.SetFullStateRequest(NetworkSession.NO_CLIENT);
        }

        private void EndWithRemainingWinner(int loserClientID, int reason)
        {
            int winnerClientID = NetworkSession.NO_CLIENT;
            IReadOnlyList<SessionPeer> peers = session.Peers;

            for (int i = 0; i < peers.Count; i++)
            {
                if (peers[i].clientID != loserClientID && peers[i].role == (int)PeerRole.Player && peers[i].isConnected)
                {
                    winnerClientID = peers[i].clientID;
                    break;
                }
            }

            End(winnerClientID, reason);
        }

        private void End(int winnerClientID, int reason)
        {
            if (session.Phase == SessionPhases.ENDED)
                return;

            session.SetPause(NetworkSession.NO_CLIENT, 0);
            session.SetResult(winnerClientID, reason);
            endGraceSecondsLeft = matchEndGraceSeconds;
            NetBananaConsole.Log($"Match ended: winner {winnerClientID}, reason {reason}");
            EventBus.Raise<MatchEndedEvent>(winnerClientID, reason);
        }

        private void TickClient()
        {
            bool isRestoreKnown = session.RestoringClientID == NetworkAuthority.LocalClientID || session.IsPlaying || session.HasEnded;

            if (isAwaitingRestore && !isRestoreKnown)
                return;

            isAwaitingRestore = false;
            NetworkAuthority.SetRestoringClient(session.RestoringClientID == NetworkSession.NO_CLIENT ? NetworkAuthority.NO_CLIENT_ID : session.RestoringClientID);

            if (session.RestoringClientID == NetworkAuthority.LocalClientID)
                return;

            int request = session.FullStateRequestedForClientID;

            if (request == lastHandledFullStateRequest)
                return;

            lastHandledFullStateRequest = request;

            if (request == NetworkSession.NO_CLIENT || request == NetworkAuthority.LocalClientID || NetworkAuthority.LocalRole != PeerRole.Player)
                return;

            PeerRegistry.CollectAdmitted(peersBuffer);

            if (peersBuffer.Count == 0)
                return;

            IReadOnlyList<uint> rootIDs = SnapshotTaker.RootIDs;
            List<uint> gameRootIDs = new List<uint>();

            for (int i = 0; i < rootIDs.Count; i++)
            {
                if (rootIDs[i] >= NetworkFactory.FIRST_SPAWNED_NETWORK_ID)
                    gameRootIDs.Add(rootIDs[i]);
            }

            for (int i = 0; i < gameRootIDs.Count; i++)
            {
                SnapshotTaker.PushFullState(gameRootIDs[i], peersBuffer[0]);
            }

            session.ConfirmStateSent(request);
        }
    }
}
