using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Connections;
using NetBanana.Messages.ArchitecturalTypes;
using NetBanana.Packets;
using NetBanana.Ping.Events;

namespace NetBanana.Ping
{
    public sealed class PingMonitor : IService
    {
        public bool IsPersistance => false;

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private PeerRegistry PeerRegistry => ServiceProvider.Instance.GetService<PeerRegistry>();
        private PacketSender PacketSender => ServiceProvider.Instance.GetService<PacketSender>();
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private readonly List<Peer> admittedPeers;
        private readonly List<Peer> timedOutPeers;
        private float secondsSinceLastPing;
        private bool isEnabled;

        public PingMonitor()
        {
            admittedPeers = new List<Peer>();
            timedOutPeers = new List<Peer>();
            secondsSinceLastPing = 0f;
            isEnabled = true;
        }

        public void SetEnabled(bool isEnabled)
        {
            this.isEnabled = isEnabled;
        }

        public void Tick(float deltaTime)
        {
            if (!isEnabled)
                return;

            NetworkSettings settings = NetworkService.Settings;
            PeerRegistry.CollectAdmitted(admittedPeers);
            secondsSinceLastPing += deltaTime;
            bool shouldPing = secondsSinceLastPing >= settings.PingInterval;

            if (shouldPing)
                secondsSinceLastPing = 0f;

            timedOutPeers.Clear();

            for (int i = 0; i < admittedPeers.Count; i++)
            {
                Peer peer = admittedPeers[i];
                peer.AddPingTime(deltaTime);

                if (shouldPing)
                    PacketSender.SendMessage(peer, new NetPing(DateTime.UtcNow.Ticks), PacketMetadata.Simple);

                float clientTimeout = NetworkService.IsHandshakeCompleted ? settings.ClientTimeout : settings.ServerConnectRetrySeconds;
                float timeout = NetworkService.IsServer ? settings.ServerTimeout : clientTimeout;

                if (peer.SecondsSincePing > timeout)
                    timedOutPeers.Add(peer);
            }

            for (int i = 0; i < timedOutPeers.Count; i++)
            {
                if (NetworkService.IsServer)
                {
                    EventBus.Raise<PeerTimedOutEvent>(timedOutPeers[i].ConnectionID, timedOutPeers[i].ClientID);
                    NetworkService.OnPeerTimedOut(timedOutPeers[i]);
                }
                else
                {
                    EventBus.Raise<ConnectionLostEvent>();
                    NetworkService.OnConnectionLost();
                }
            }
        }

        public void OnPing(Peer peer, long sentTicks)
        {
            peer.ResetPingTimer();
            PacketSender.SendMessage(peer, new NetPong(sentTicks), PacketMetadata.Simple);
        }

        public void OnPong(Peer peer, long echoedTicks)
        {
            peer.ResetPingTimer();
            float roundTripSeconds = (float)TimeSpan.FromTicks(DateTime.UtcNow.Ticks - echoedTicks).TotalSeconds;
            peer.SetRoundTrip(roundTripSeconds);
            EventBus.Raise<RoundTripMeasuredEvent>(peer.ClientID, roundTripSeconds);
        }
    }
}
