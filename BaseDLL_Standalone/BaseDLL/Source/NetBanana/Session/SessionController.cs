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
using NetBanana.RPC;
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
        private RPCMapper RPCMapper => ServiceProvider.Instance.GetService<RPCMapper>();
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private readonly List<string> expectedPlayerNames;
        private readonly List<Peer> peersBuffer;
        private NetworkSession session;
        private int expectedPlayerCount;
        private float reconnectWindowSeconds;
        private float matchEndGraceSeconds;
        private float pauseSecondsLeft;
        private float endGraceSecondsLeft;
        private bool hasRaisedFinished;
        private int lastHandledFullStateRequest;
        private bool isSubscribed;

        public NetworkSession Session => session;
        public IReadOnlyList<string> ExpectedPlayerNames => expectedPlayerNames;
        public float ReconnectWindowSeconds => reconnectWindowSeconds;

        public SessionController()
        {
            expectedPlayerNames = new List<string>();
            peersBuffer = new List<Peer>();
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
            expectedPlayerNames.Clear();

            for (int i = 0; i < expectedNames.Count; i++)
            {
                expectedPlayerNames.Add(expectedNames[i]);
            }

            session.SetMapID(mapID);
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

        public void OnStateSent(int restoredClientID)
        {
            if (session.RestoringClientID == restoredClientID)
            {
                session.SetRestoringClient(NetworkSession.NO_CLIENT);
                NetworkAuthority.SetRestoringClient(NetworkAuthority.NO_CLIENT_ID);
                session.SetPhase(SessionPhases.PLAYING);
                EventBus.Raise<MatchResumedEvent>(restoredClientID);
                NetBananaConsole.Log($"Client {restoredClientID} restored, match resumed");
            }

            if (session.FullStateRequestedForClientID == restoredClientID)
                session.SetFullStateRequest(NetworkSession.NO_CLIENT);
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
            if (session == null || !NetworkAuthority.IsServer)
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

            if (session.Phase == SessionPhases.WAITING_FOR_PLAYERS && session.CountConnected(PeerRole.Player) >= expectedPlayerCount)
                StartMatch();
        }

        private void OnPeerDisconnected(in PeerDisconnectedEvent peerDisconnectedEvent)
        {
            if (session == null || !NetworkAuthority.IsServer || !peerDisconnectedEvent.wasAdmitted)
                return;

            int clientID = peerDisconnectedEvent.clientID;
            RPCMapper.ForgetClient(clientID);

            if (!session.TryGetPeer(clientID, out SessionPeer peer))
                return;

            peer.isConnected = false;
            session.SetPeer(peer);

            if (peer.role != (int)PeerRole.Player || session.Phase != SessionPhases.PLAYING)
                return;

            DisconnectReason reason = (DisconnectReason)peerDisconnectedEvent.reason;
            bool isAbrupt = reason == DisconnectReason.TimedOut || reason == DisconnectReason.ConnectionLost;

            if (isAbrupt && reconnectWindowSeconds > 0f)
            {
                Pause(clientID);
                return;
            }

            int endReason = reason == DisconnectReason.Banned ? SessionEndReasons.OPPONENT_BANNED :
                (isAbrupt ? SessionEndReasons.OPPONENT_TIMED_OUT : SessionEndReasons.OPPONENT_LEFT);
            EndWithRemainingWinner(clientID, endReason);
        }

        private void StartMatch()
        {
            int matchSeed = Environment.TickCount;
            session.SetMatchSeed(matchSeed);
            session.SetPhase(SessionPhases.PLAYING);
            ReplayRecorder.Begin(NetworkService.Now);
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

        private void SendFullStateTo(int clientID)
        {
            if (!PeerRegistry.TryGetByClient(clientID, out Peer peer))
                return;

            SnapshotTaker.PushFullStateOfAll(peer);

            if (NetworkAuthority.Mode == NetworkAuthorityMode.ClientAuthoritative)
                session.SetFullStateRequest(clientID);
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
            NetworkAuthority.SetRestoringClient(session.RestoringClientID == NetworkSession.NO_CLIENT ? NetworkAuthority.NO_CLIENT_ID : session.RestoringClientID);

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
