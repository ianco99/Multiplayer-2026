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
        Dictionary<int, Dictionary<PacketType, Dictionary<uint, NetworkPacket>>> sentPackets =
            new Dictionary<int, Dictionary<PacketType, Dictionary<uint, NetworkPacket>>>();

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
            int receivedPacketClient = receivePacketEvent.netPacket.clientId;

            if (sentPackets.ContainsKey(receivedPacketClient))
            {
                if (sentPackets[receivedPacketClient].ContainsKey(receivedPacketType))
                {
                    if (sentPackets[receivedPacketClient][receivedPacketType].ContainsKey(receivePacketEvent.netPacket.packetId))
                    {
                        NetBananaConsole.Log("Deleted saved important packet");
                        sentPackets[receivedPacketClient][receivedPacketType].Remove(receivePacketEvent.netPacket.packetId);
                    }
                }

            }
        }

        public void HandleSend(in SentImportantPacketEvent sentPacketEvent)
        {
            PacketType packetType = sentPacketEvent.netPacket.packetType;
            int packetClientId = sentPacketEvent.netPacket.clientId;
            uint packetId = sentPacketEvent.netPacket.packetId;

            if (sentPackets.ContainsKey(packetClientId))
            {
                if (sentPackets[packetClientId].ContainsKey(packetType))
                {
                    if (sentPackets[packetClientId][packetType].ContainsKey(sentPacketEvent.netPacket.packetId))
                    {
                        NetBananaConsole.Log(
                            $"ALREADY SENT PACKET WITH ID: {sentPacketEvent.netPacket.packetId}. ARE YOU SURE YOU WANT TO SEND THE SAME PACKET???");
                        sentPackets[packetClientId][packetType][sentPacketEvent.netPacket.packetId] = sentPacketEvent.netPacket;
                    }
                    else
                    {
                        NetBananaConsole.Log("Sending packet");
                        sentPackets[packetClientId][packetType].Add(sentPacketEvent.netPacket.packetId,
                            sentPacketEvent.netPacket);
                    }
                }
            }
            else
            {
                sentPackets.Add(packetClientId, new Dictionary<PacketType, Dictionary<uint, NetworkPacket>>());
                sentPackets[packetClientId].Add(packetType, new Dictionary<uint, NetworkPacket>());
                sentPackets[packetClientId][packetType].Add(sentPacketEvent.netPacket.packetId, sentPacketEvent.netPacket);
            }

            TaskScheduler.Schedule(() => DeletePacket(packetClientId, packetType, packetId), NetworkService.Connections[packetClientId].lastPingElapsed * 3);
        }

        private void DeletePacket(int clientId, PacketType packetType, uint packetId)
        {
            if(sentPackets.ContainsKey(clientId))
            {
                if (sentPackets[clientId].ContainsKey(packetType))
                {
                    if (sentPackets[clientId][packetType].ContainsKey(packetId))
                    {
                        sentPackets[clientId][packetType].Remove(packetId);
                    }
                }
            }
        }
    }
}