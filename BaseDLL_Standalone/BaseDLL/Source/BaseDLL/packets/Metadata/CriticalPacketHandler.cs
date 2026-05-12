using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Network.Events;
using Network.interfaces;
using Network.Packets;
using System;
using System.Collections.Generic;
using System.Net;
using Network.BaseDLL;

namespace Network.Packets
{
    internal class CriticalPacketHandler : MetadataHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        
        PacketRegistry<int, PacketType, uint, NetworkPacket> sentPackets = new PacketRegistry<int, PacketType, uint, NetworkPacket>();
        Dictionary<int, Dictionary<PacketType, uint>> lastPacketIds = new Dictionary<int, Dictionary<PacketType, uint>>();

        Dictionary<int, Dictionary<PacketType, SortedDictionary<uint, NetworkPacket>>> toExecutePackets = new Dictionary<int, Dictionary<PacketType, SortedDictionary<uint, NetworkPacket>>>();

        PacketRegistry<int, PacketType, uint, NetworkPacket> savedPackets = new PacketRegistry<int, PacketType, uint, NetworkPacket>();

        public CriticalPacketHandler()
        {
            EventBus.Subscribe<ReceivedFirstCriticalPacketEvent>(HandleFirstReceive);
            EventBus.Subscribe<ReceivedCriticalPacketEvent>(HandleReceive);
            EventBus.Subscribe<ReceivedAcknowledgeCriticalPacketEvent>(HandleReceiveAcknowledge);
            EventBus.Subscribe<SentCriticalPacketEvent>(HandleSend);
        }

        private void HandleFirstReceive(in ReceivedFirstCriticalPacketEvent receivedCriticalPacketEvent)
        {
            NetBananaConsole.Error("Handling critical packet");

            bool newEntry = false;
            bool executeFlag = false;

            PacketType packetType = receivedCriticalPacketEvent.netPacket.packetType;
            int clientId = receivedCriticalPacketEvent.netPacket.clientId;

            if (!lastPacketIds.ContainsKey(clientId))
            {
                lastPacketIds.Add(clientId, new Dictionary<PacketType, uint>());
            }

            if (!lastPacketIds[clientId].ContainsKey(packetType))
            {
                lastPacketIds[clientId].Add(packetType, receivedCriticalPacketEvent.netPacket.packetId);
                newEntry = true;
            }


            if (lastPacketIds[clientId][packetType] < receivedCriticalPacketEvent.netPacket.packetId || newEntry)
            {

                if ((lastPacketIds[clientId][packetType] + 1) == receivedCriticalPacketEvent.netPacket.packetId || newEntry)
                {
                    executeFlag = true;
                }
                else
                {
                    if (!toExecutePackets.ContainsKey(clientId))
                    {
                        toExecutePackets.Add(clientId, new Dictionary<PacketType, SortedDictionary<uint, NetworkPacket>>());
                    }

                    if (!toExecutePackets[clientId].ContainsKey(packetType))
                    {
                        toExecutePackets[clientId].Add(packetType, new SortedDictionary<uint, NetworkPacket>());
                    }

                    if (toExecutePackets[clientId][packetType].ContainsKey(receivedCriticalPacketEvent.netPacket.packetId))
                    {
                        NetBananaConsole.Log("This packet was already saved");
                    }
                    else
                    {
                        toExecutePackets[clientId][packetType].Add(receivedCriticalPacketEvent.netPacket.packetId, receivedCriticalPacketEvent.netPacket);
                    }
                }
            }

            //EventBus.Raise<SendAcknowledgeFirstCriticalPacketEvent>(receivedCriticalPacketEvent.netPacket, receivedCriticalPacketEvent.IPEndPoint);

            if (executeFlag)
            {
                SavePacket(receivedCriticalPacketEvent.netPacket);
                EventBus.Raise<ExecuteFirstCriticalPacketEvent>(receivedCriticalPacketEvent.netPacket, receivedCriticalPacketEvent.IPEndPoint.Address.GetAddressBytes() ,receivedCriticalPacketEvent.IPEndPoint.Port);
                lastPacketIds[clientId][packetType] = receivedCriticalPacketEvent.netPacket.packetId;
                ExecutePendingPackets(clientId, packetType);
            }
        }

        private void HandleSend(in SentCriticalPacketEvent sentCriticalPacketEvent)
        {
            PacketType packetType = sentCriticalPacketEvent.netPacket.packetType;
            int clientId = sentCriticalPacketEvent.netPacket.clientId;

            if (sentPackets.Contains(clientId, packetType, sentCriticalPacketEvent.netPacket.packetId))
            {
                NetBananaConsole.Log("Sending already saved packet. Are you sure whatever it is that you are sending is worth it?");
                sentPackets.Add(clientId, packetType, sentCriticalPacketEvent.netPacket.packetId, sentCriticalPacketEvent.netPacket);
            }
            else
            {
                sentPackets.Add(clientId, packetType, sentCriticalPacketEvent.netPacket.packetId, sentCriticalPacketEvent.netPacket);
            }
        }

        private void HandleReceiveAcknowledge(in ReceivedAcknowledgeCriticalPacketEvent receivedAcknowledgeCriticalPacketEvent)
        {
            NetBananaConsole.Log("Handling acknowledgement packet");
            PacketType receivedPacketType = receivedAcknowledgeCriticalPacketEvent.packetType;
            int clientId = receivedAcknowledgeCriticalPacketEvent.clientId;

            if (sentPackets.Contains(clientId, receivedPacketType, receivedAcknowledgeCriticalPacketEvent.packetID))
            {
                // Critical Packets NEVER delete. Right now they get deleted when acknowledged.
                // NetBananaConsole.Log("Deleted saved important sortable packet");
                // sentPackets.Remove(clientId, receivedPacketType, receivedAcknowledgeCriticalPacketEvent.packetID);
            }
        }

        public void HandleReceive(in ReceivedCriticalPacketEvent receivedCriticalPacketEvent)
        {
            NetBananaConsole.Log("Handling critical packet");

            bool newEntry = false;
            bool executeFlag = false;

            PacketType packetType = receivedCriticalPacketEvent.netPacket.packetType;
            int clientId = receivedCriticalPacketEvent.netPacket.clientId;

            if (!lastPacketIds.ContainsKey(clientId))
            {
                lastPacketIds.Add(clientId, new Dictionary<PacketType, uint>());
            }

            if (!lastPacketIds[clientId].ContainsKey(packetType))
            {
                lastPacketIds[clientId].Add(packetType, receivedCriticalPacketEvent.netPacket.packetId);
                newEntry = true;
            }


            if (lastPacketIds[clientId][packetType] < receivedCriticalPacketEvent.netPacket.packetId || newEntry)
            {

                if ((lastPacketIds[clientId][packetType] + 1) == receivedCriticalPacketEvent.netPacket.packetId || newEntry)
                {
                    executeFlag = true;
                }
                else
                {
                    if (!toExecutePackets.ContainsKey(clientId))
                    {
                        toExecutePackets.Add(clientId, new Dictionary<PacketType, SortedDictionary<uint, NetworkPacket>>());
                    }

                    if (!toExecutePackets[clientId].ContainsKey(packetType))
                    {
                        toExecutePackets[clientId].Add(packetType, new SortedDictionary<uint, NetworkPacket>());
                    }

                    if (toExecutePackets[clientId][packetType].ContainsKey(receivedCriticalPacketEvent.netPacket.packetId))
                    {
                        NetBananaConsole.Log("This packet was already saved");
                    }
                    else
                    {
                        toExecutePackets[clientId][packetType].Add(receivedCriticalPacketEvent.netPacket.packetId, receivedCriticalPacketEvent.netPacket);
                    }
                }
            }

            //EventBus.Raise<SendAcknowledgeCriticalPacketEvent>(receivedCriticalPacketEvent.netPacket);

            if (executeFlag)
            {
                SavePacket(receivedCriticalPacketEvent.netPacket);
                EventBus.Raise<ExecuteFirstCriticalPacketEvent>(receivedCriticalPacketEvent.netPacket, receivedCriticalPacketEvent.IPEndPoint.Address.GetAddressBytes(), receivedCriticalPacketEvent.IPEndPoint.Port);
                lastPacketIds[clientId][packetType] = receivedCriticalPacketEvent.netPacket.packetId;
                ExecutePendingPackets(clientId, packetType);
            }

        }

        private void ExecutePendingPackets(int clientId, PacketType packetType)
        {
            if (toExecutePackets.ContainsKey(clientId) && toExecutePackets[clientId].ContainsKey(packetType))
            {
                SortedDictionary<uint, NetworkPacket> dictionary = toExecutePackets[clientId][packetType];

                foreach (KeyValuePair<uint, NetworkPacket> item in dictionary)
                {
                    EventBus.Raise<ExecuteFirstCriticalPacketEvent>(item.Value, NetworkService.Connections[clientId].ipEndPoint.Address.GetAddressBytes(), NetworkService.Connections[clientId].ipEndPoint.Port);
                    lastPacketIds[clientId][packetType] = item.Key;
                }

                toExecutePackets[clientId][packetType].Clear();
                toExecutePackets[clientId].Remove(packetType);
            }
        }

        private void SavePacket(NetworkPacket packet)
        {
            if (savedPackets.Contains(packet.clientId, packet.packetType, packet.packetId))
            {
                NetBananaConsole.Log("Critical Packet already saved");
            }
            else
            {
                savedPackets.Add(packet.clientId, packet.packetType, packet.packetId, packet);
            }
        }
    }
}
