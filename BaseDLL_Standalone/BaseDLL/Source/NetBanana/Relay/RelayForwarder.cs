using System.Collections.Generic;
using ianco99.ToolBox.Services;
using NetBanana.Authority;
using NetBanana.Connections;
using NetBanana.Logs;
using NetBanana.Packets;
using NetBanana.Replay;
using NetBanana.Sync;

namespace NetBanana.Relay
{
    public sealed class RelayForwarder : IService
    {
        public bool IsPersistance => false;

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkAuthorityRegistry NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthorityRegistry>();
        private SnapshotTaker SnapshotTaker => ServiceProvider.Instance.GetService<SnapshotTaker>();
        private PeerRegistry PeerRegistry => ServiceProvider.Instance.GetService<PeerRegistry>();
        private PacketSender PacketSender => ServiceProvider.Instance.GetService<PacketSender>();
        private ReplayRecorder ReplayRecorder => ServiceProvider.Instance.GetService<ReplayRecorder>();

        private readonly List<Peer> admittedPeersBuffer;
        private bool isEnabled;

        public bool IsEnabled => isEnabled;

        public RelayForwarder()
        {
            admittedPeersBuffer = new List<Peer>();
        }

        public void SetEnabled(bool isEnabled)
        {
            this.isEnabled = isEnabled;
        }

        internal bool TryForward(ReplicationMessage message)
        {
            if (!isEnabled || !NetworkAuthority.IsServer)
                return false;

            uint rootID = message.RootID;

            if (NetworkAuthority.AuthorityClientOf(rootID) == Peer.SERVER_CLIENT_ID)
                return false;

            if (!NetworkAuthority.IsKnownRoot(rootID))
            {
                NetBananaConsole.Warning($"Relay dropped a message for unknown root {rootID}");
                return true;
            }

            int ownerClientID = NetworkAuthority.OwnerOf(rootID);
            int authorClientID = message.AuthorClientID;
            bool isFromOwner = authorClientID == ownerClientID;

            if (isFromOwner)
            {
                ForwardToAllExcept(message, authorClientID);
                ReplayRecorder.RecordExecuted(message, NetworkService.Now);

                return true;
            }

            if (message.IsRPC || NetworkAuthority.RestoringClientID == ownerClientID)
            {
                ForwardToClient(message, ownerClientID);
                return true;
            }

            NetBananaConsole.Warning($"Relay dropped a write to root {rootID} from client {authorClientID}, owner is {ownerClientID}");
            return true;
        }

        private void ForwardToAllExcept(ReplicationMessage message, int excludedClientID)
        {
            PeerRegistry.CollectAdmitted(admittedPeersBuffer);

            for (int i = 0; i < admittedPeersBuffer.Count; i++)
            {
                if (admittedPeersBuffer[i].ClientID != excludedClientID)
                    PacketSender.SendReplication(admittedPeersBuffer[i], message, message.AuthorClientID);
            }
        }

        private void ForwardToClient(ReplicationMessage message, int clientID)
        {
            if (PeerRegistry.TryGetByClient(clientID, out Peer peer))
                PacketSender.SendReplication(peer, message, message.AuthorClientID);
        }
    }
}
