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
    //TODO: adapt this for multiple clients. This assumes there are only 2 clients in the game
    internal class ImportantPacketHandler : MetadataHandler
    {
        Dictionary<PacketType, Dictionary<uint, NetworkPacket>> sentPackets =
            new Dictionary<PacketType, Dictionary<uint, NetworkPacket>>();

        Dictionary<PacketType, List<uint>> receivedPackets = new Dictionary<PacketType, List<uint>>();

        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        TaskScheduler TaskScheduler => ServiceProvider.Instance.GetService<TaskScheduler>();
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
                EventBus.Raise<ExecuteImportantPacketEvent>(receivePacketEvent.netPacket);

        }

        public void HandleReceiveAcknowledge(in ReceivedImportantAcknowledgePacketEvent receivePacketEvent)
        {
            NetBananaConsole.Log("Handling acknowledgement packet");
            PacketType receivedPacketType = receivePacketEvent.netPacket.packetType;

            if (sentPackets.ContainsKey(receivedPacketType))
            {
                if (sentPackets[receivedPacketType].ContainsKey(receivePacketEvent.netPacket.packetId))
                {
                    NetBananaConsole.Log("Deleted saved important packet");
                    sentPackets[receivedPacketType].Remove(receivePacketEvent.netPacket.packetId);
                }
            }
        }

        public void HandleSend(in SentImportantPacketEvent sentPacketEvent)
        {
            PacketType sentPacketType = sentPacketEvent.netPacket.packetType;

            if (sentPackets.ContainsKey(sentPacketType))
            {
                if (sentPackets[sentPacketType].ContainsKey(sentPacketEvent.netPacket.packetId))
                {
                    NetBananaConsole.Log(
                        $"ALREADY SENT PACKET WITH ID: {sentPacketEvent.netPacket.packetId}. ARE YOU SURE YOU WANT TO SEND THE SAME PACKET???");
                    sentPackets[sentPacketType][sentPacketEvent.netPacket.packetId] = sentPacketEvent.netPacket;
                }
                else
                {
                    NetBananaConsole.Log("Sending packet");
                    sentPackets[sentPacketType].Add(sentPacketEvent.netPacket.packetId,
                        sentPacketEvent.netPacket);
                }
            }
            else
            {
                sentPackets.Add(sentPacketType, new Dictionary<uint, NetworkPacket>() { { sentPacketEvent.netPacket.packetId, sentPacketEvent.netPacket } });
            }

            uint packetId = sentPacketEvent.netPacket.packetId;
            PacketType packetType = sentPacketEvent.netPacket.packetType;
            TaskScheduler.Schedule(() => DeletePacket(packetType, packetId), NetworkService.Connections[0].lastPingElapsed * 3);
        }

        private void DeletePacket(PacketType packetType, uint packetId)
        {
            if (sentPackets.ContainsKey(packetType))
            {
                if (sentPackets[packetType].ContainsKey(packetId))
                {
                    sentPackets[packetType].Remove(packetId);
                }
            }
        }
    }
}