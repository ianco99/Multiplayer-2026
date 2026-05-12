using ianco99.ToolBox.DataFlow;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Network.BaseDLL;
using Network.Events;
using Network.interfaces;
using Network.Packets;
using System.Collections.Generic;

namespace Network.Packets
{
    internal class ImportantPacketHandler : MetadataHandler
    {
        PacketRegistry<int, PacketType, uint, NetworkPacket> sentPackets = new PacketRegistry<int, PacketType, uint, NetworkPacket>();

        Dictionary<PacketType, List<uint>> receivedPackets = new Dictionary<PacketType, List<uint>>();

        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        TaskerScheduler TaskScheduler => ServiceProvider.Instance.GetService<TaskerScheduler>();
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        public ImportantPacketHandler()
        {
            EventBus.Subscribe<ReceivedImportantPacketEvent>(HandleReceive);
            EventBus.Subscribe<ReceivedImportantAcknowledgePacketEvent>(HandleReceiveAcknowledge);
            EventBus.Subscribe<SentImportantPacketEvent>(HandleSend);
        }

        public void HandleReceive(in ReceivedImportantPacketEvent receivePacketEvent)
        {
            NetBananaConsole.Log("Handling important packet");
            uint receivedPacketId = receivePacketEvent.netPacket.packetId;
            PacketType receivedPacketType = receivePacketEvent.netPacket.packetType;

            bool executeFlag = false;

            if (receivedPackets.ContainsKey(receivedPacketType))
            {
                if (receivedPackets[receivedPacketType].Contains(receivedPacketId))
                {
                    NetBananaConsole.Log("Already received packet");
                }
                else
                {
                    NetBananaConsole.Log("Received new packet");
                    receivedPackets[receivedPacketType].Add(receivedPacketId);
                    executeFlag = true;
                }
            }
            else
            {
                receivedPackets.Add(receivedPacketType, new List<uint>() { receivedPacketId });

                NetBananaConsole.Log("Received new packet");
                executeFlag = true;
            }

            EventBus.Raise<AcknowledgeImportantPacketEvent>(receivedPacketType, receivedPacketId,
                receivePacketEvent.netPacket.clientId);

            if (executeFlag)
                EventBus.Raise<ExecuteFirstCriticalPacketEvent>(receivePacketEvent.netPacket, receivePacketEvent.address, receivePacketEvent.port);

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