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
    internal sealed class PingMonitor : IService
    {
        public bool IsPersistance => false;

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private PeerRegistry PeerRegistry => ServiceProvider.Instance.GetService<PeerRegistry>();
        private PacketSender PacketSender => ServiceProvider.Instance.GetService<PacketSender>();
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private readonly List<Peer> admittedPeersBuffer;
        private readonly List<Peer> timedOutPeersBuffer;
        private float secondsSinceLastPing;
        private bool isEnabled;

        public PingMonitor()
        {
            admittedPeersBuffer = new List<Peer>();
            timedOutPeersBuffer = new List<Peer>();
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
            PeerRegistry.CollectAdmitted(admittedPeersBuffer);
            secondsSinceLastPing += deltaTime;
            bool shouldPing = secondsSinceLastPing >= settings.PingInterval;

            if (shouldPing)
                secondsSinceLastPing = 0f;

            timedOutPeersBuffer.Clear();

            for (int i = 0; i < admittedPeersBuffer.Count; i++)
            {
                Peer peer = admittedPeersBuffer[i];
                peer.AddPingTime(deltaTime);

                if (shouldPing)
                    PacketSender.SendMessage(peer, new NetPing(DateTime.UtcNow.Ticks), PacketMetadata.Simple);

                if (!NetworkService.IsHandshakeCompleted)
                    continue;

                float timeout = NetworkService.IsServer ? settings.ServerTimeout : settings.ClientTimeout;

                if (peer.SecondsSincePing > timeout)
                    timedOutPeersBuffer.Add(peer);
            }

            for (int i = 0; i < timedOutPeersBuffer.Count; i++)
            {
                if (NetworkService.IsServer)
                {
                    EventBus.Raise<PeerTimedOutEvent>(timedOutPeersBuffer[i].ConnectionID, timedOutPeersBuffer[i].ClientID);
                    NetworkService.OnPeerTimedOut(timedOutPeersBuffer[i]);
                }
                else
                {
                    NetworkService.OnConnectionLost($"no ping from the server for {settings.ClientTimeout} s");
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
