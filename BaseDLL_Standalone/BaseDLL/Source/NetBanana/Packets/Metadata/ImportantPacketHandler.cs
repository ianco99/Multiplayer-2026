using ianco99.ToolBox.DataFlow;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.interfaces;
using NetBanana.Packets;
using System.Collections.Generic;

namespace NetBanana.Packets
{
    internal class ImportantPacketHandler : MetadataHandler
    {
        PacketRegistry sentPackets = new PacketRegistry();

        Dictionary<int, Dictionary<PacketType, List<uint>>> receivedPackets = new Dictionary<int, Dictionary<PacketType, List<uint>>>();

        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        TaskerScheduler TaskScheduler => ServiceProvider.Instance.GetService<TaskerScheduler>();
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        public ImportantPacketHandler()
        {
            EventBus.Subscribe<ReceivedImportantPacketEvent>(HandleReceive);
            EventBus.Subscribe<ReceivedImportantAcknowledgePacketEvent>(HandleReceiveAcknowledge);
            EventBus.Subscribe<SentImportantPacketEvent>(HandleSend);
        }

        public override void Teardown()
        {
            EventBus.UnSubscribe<ReceivedImportantPacketEvent>(HandleReceive);
            EventBus.UnSubscribe<ReceivedImportantAcknowledgePacketEvent>(HandleReceiveAcknowledge);
            EventBus.UnSubscribe<SentImportantPacketEvent>(HandleSend);
        }

        public void HandleReceive(in ReceivedImportantPacketEvent receivePacketEvent)
        {
            NetBananaConsole.Log("Handling important packet");
            uint receivedPacketId = receivePacketEvent.netPacket.packetId;
            PacketType receivedPacketType = receivePacketEvent.netPacket.packetType;
            int senderClientId = receivePacketEvent.netPacket.clientId;

            bool executeFlag = false;

            if (!receivedPackets.ContainsKey(senderClientId))
            {
                receivedPackets.Add(senderClientId, new Dictionary<PacketType, List<uint>>());
            }

            Dictionary<PacketType, List<uint>> senderPackets = receivedPackets[senderClientId];

            if (senderPackets.ContainsKey(receivedPacketType))
            {
                if (senderPackets[receivedPacketType].Contains(receivedPacketId))
                {
                    NetBananaConsole.Log("Already received packet");
                }
                else
                {
                    NetBananaConsole.Log("Received new packet");
                    senderPackets[receivedPacketType].Add(receivedPacketId);
                    executeFlag = true;
                }
            }
            else
            {
                senderPackets.Add(receivedPacketType, new List<uint>() { receivedPacketId });

                NetBananaConsole.Log("Received new packet");
                executeFlag = true;
            }

            EventBus.Raise<AcknowledgeImportantPacketEvent>(receivedPacketType, receivedPacketId,
                receivePacketEvent.netPacket.clientId);

            if (executeFlag)
                EventBus.Raise<ExecutePacketEvent>(receivePacketEvent.netPacket, receivePacketEvent.address, receivePacketEvent.port);

        }

        public void HandleReceiveAcknowledge(in ReceivedImportantAcknowledgePacketEvent receivePacketEvent)
        {
            NetBananaConsole.Log("Handling acknowledgement packet");
            PacketType receivedPacketType = receivePacketEvent.netPacket.packetType;
            int receivedPacketClient = receivePacketEvent.netPacket.clientId;

            if (sentPackets.Contains(receivedPacketClient, receivedPacketType, receivePacketEvent.netPacket.packetId))
            {
                NetBananaConsole.Log("Deleted saved important packet");
                sentPackets.Remove(receivedPacketClient, receivedPacketType, receivePacketEvent.netPacket.packetId);
            }
        }

        public void HandleSend(in SentImportantPacketEvent sentPacketEvent)
        {
            PacketType packetType = sentPacketEvent.netPacket.packetType;
            int packetClientId = sentPacketEvent.netPacket.clientId;
            uint packetId = sentPacketEvent.netPacket.packetId;

            if (sentPackets.Contains(packetClientId, packetType, sentPacketEvent.netPacket.packetId))
            {
                NetBananaConsole.Log(
                    $"ALREADY SENT PACKET WITH ID: {sentPacketEvent.netPacket.packetId}. ARE YOU SURE YOU WANT TO SEND THE SAME PACKET???");
                sentPackets.Add(packetClientId, packetType, sentPacketEvent.netPacket.packetId, sentPacketEvent.netPacket);
            }
            else
            {
                NetBananaConsole.Log("Sending packet");
                sentPackets.Add(packetClientId, packetType, sentPacketEvent.netPacket.packetId, sentPacketEvent.netPacket);
            }

            TaskScheduler.Schedule(() => DeletePacket(packetClientId, packetType, packetId), NetworkService.Connections[packetClientId].lastPingElapsed * 3);
        }

        private void DeletePacket(int clientId, PacketType packetType, uint packetId)
        {
            if (sentPackets.Contains(clientId, packetType, packetId))
            {
                sentPackets.Remove(clientId, packetType, packetId);
            }
        }
    }
}