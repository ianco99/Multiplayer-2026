using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ianco99.ToolBox.Services;
using NetBanana.Authority;
using NetBanana.Connections;
using NetBanana.Packets;
using NetBanana.Sync;

namespace NetBanana.Session
{
    public sealed class NetworkSession
    {
        public const int NO_CLIENT = NetworkAuthorityRegistry.NO_CLIENT_ID;

        private SessionController SessionController => ServiceProvider.Instance.GetService<SessionController>();

        [Net(0, PacketMetadata.Critical)] private List<SessionPeer> peers = new List<SessionPeer>();
        [Net(1, PacketMetadata.Critical)] private int phase = SessionPhases.WAITING_FOR_PLAYERS;
        [Net(2, PacketMetadata.Critical)] private int winnerClientID = NO_CLIENT;
        [Net(3, PacketMetadata.Critical)] private int endReason = SessionEndReasons.NONE;
        [Net(4, PacketMetadata.Critical)] private int pausedForClientID = NO_CLIENT;
        [Net(5, PacketMetadata.Important)] private int reconnectSecondsLeft;
        [Net(6, PacketMetadata.Critical)] private int matchSeed;
        [Net(7, PacketMetadata.Critical)] private int restoringClientID = NO_CLIENT;
        [Net(8, PacketMetadata.Critical)] private int fullStateRequestedForClientID = NO_CLIENT;
        [Net(9, PacketMetadata.Critical)] private string mapID = string.Empty;

        public IReadOnlyList<SessionPeer> Peers => peers;
        public int Phase => phase;
        public int WinnerClientID => winnerClientID;
        public int EndReason => endReason;
        public int PausedForClientID => pausedForClientID;
        public int ReconnectSecondsLeft => reconnectSecondsLeft;
        public int MatchSeed => matchSeed;
        public int RestoringClientID => restoringClientID;
        public int FullStateRequestedForClientID => fullStateRequestedForClientID;
        public string MapID => mapID;
        public bool IsPlaying => phase == SessionPhases.PLAYING;
        public bool HasEnded => phase == SessionPhases.ENDED;

        public bool TryGetPeer(int clientID, out SessionPeer peer)
        {
            for (int i = 0; i < peers.Count; i++)
            {
                if (peers[i].clientID != clientID)
                    continue;

                peer = peers[i];
                return true;
            }

            peer = default;
            return false;
        }

        public string NameOf(int clientID)
        {
            return TryGetPeer(clientID, out SessionPeer peer) ? peer.name : $"Client {clientID}";
        }

        public int CountConnected(PeerRole role)
        {
            int count = 0;

            for (int i = 0; i < peers.Count; i++)
            {
                if (peers[i].isConnected && peers[i].role == (int)role)
                    count++;
            }

            return count;
        }

        public void SetPeer(SessionPeer peer)
        {
            for (int i = 0; i < peers.Count; i++)
            {
                if (peers[i].clientID != peer.clientID)
                    continue;

                peers[i] = peer;
                return;
            }

            peers.Add(peer);
        }

        public void SetPhase(int phase)
        {
            this.phase = phase;
        }

        public void SetResult(int winnerClientID, int endReason)
        {
            this.winnerClientID = winnerClientID;
            this.endReason = endReason;
            phase = SessionPhases.ENDED;
        }

        public void SetPause(int pausedForClientID, int reconnectSecondsLeft)
        {
            this.pausedForClientID = pausedForClientID;
            this.reconnectSecondsLeft = reconnectSecondsLeft;
        }

        public void SetMatchSeed(int matchSeed)
        {
            this.matchSeed = matchSeed;
        }

        public void SetRestoringClient(int clientID)
        {
            restoringClientID = clientID;
        }

        public void SetFullStateRequest(int clientID)
        {
            fullStateRequestedForClientID = clientID;
        }

        public void SetMapID(string mapID)
        {
            this.mapID = mapID;
        }

        [RPC(0, RPCTarget.Authority, PacketMetadata.Critical)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void DeclareWinner(int winnerClientID, int reason)
        {
            SessionController.OnWinnerDeclared(winnerClientID, reason);
        }

        [RPC(1, RPCTarget.Authority, PacketMetadata.Critical)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void Forfeit()
        {
            SessionController.OnForfeit();
        }

        [RPC(2, RPCTarget.Authority, PacketMetadata.Critical)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void ConfirmStateSent(int restoredClientID)
        {
            SessionController.OnStateSent(restoredClientID);
        }
    }
}
