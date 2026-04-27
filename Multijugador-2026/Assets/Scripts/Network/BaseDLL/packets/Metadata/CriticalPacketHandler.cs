using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Network.Events;
using Network.interfaces;
using Network.Packets;
using System;
using System.Collections.Generic;

namespace Network.Packets
{
    internal class CriticalPacketHandler : MetadataHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        Dictionary<PacketType, Dictionary<uint, NetworkPacket>> sentPackets = new Dictionary<PacketType, Dictionary<uint, NetworkPacket>>();
        Dictionary<PacketType, uint> lastPacketIds = new Dictionary<PacketType, uint>();

        SortedDictionary<PacketType, SortedDictionary<uint, NetworkPacket>> toExecutePackets = new SortedDictionary<PacketType, SortedDictionary<uint, NetworkPacket>>();

        Dictionary<PacketType, Dictionary<uint, NetworkPacket>> savedPackets = new Dictionary<PacketType, Dictionary<uint, NetworkPacket>>();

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

            if (!lastPacketIds.ContainsKey(packetType))
            {
                lastPacketIds.Add(receivedCriticalPacketEvent.netPacket.packetType, receivedCriticalPacketEvent.netPacket.packetId);
                newEntry = true;
            }


            if (lastPacketIds[packetType] < receivedCriticalPacketEvent.netPacket.packetId || newEntry)
            {

                if ((lastPacketIds[packetType] + 1) == receivedCriticalPacketEvent.netPacket.packetId || newEntry)
                {
                    executeFlag = true;
                }
                else
                {
                    if (!toExecutePackets.ContainsKey(packetType))
                    {
                        toExecutePackets.Add(packetType, new SortedDictionary<uint, NetworkPacket>());
                    }

                    if (toExecutePackets[packetType].ContainsKey(receivedCriticalPacketEvent.netPacket.packetId))
                    {
                        NetBananaConsole.Log("This packet was already saved");
                    }
                    else
                    {
                        toExecutePackets[packetType].Add(receivedCriticalPacketEvent.netPacket.packetId, receivedCriticalPacketEvent.netPacket);
                    }
                }
            }

            //EventBus.Raise<SendAcknowledgeFirstCriticalPacketEvent>(receivedCriticalPacketEvent.netPacket, receivedCriticalPacketEvent.IPEndPoint);

            if (executeFlag)
            {
                SavePacket(receivedCriticalPacketEvent.netPacket);
                EventBus.Raise<ExecuteFirstCriticalPacketEvent>(receivedCriticalPacketEvent.netPacket, receivedCriticalPacketEvent.IPEndPoint);
                lastPacketIds[packetType] = receivedCriticalPacketEvent.netPacket.packetId;
                ExecutePendingPackets(packetType);
            }
        }

        private void HandleSend(in SentCriticalPacketEvent sentCriticalPacketEvent)
        {
            PacketType packetType = sentCriticalPacketEvent.netPacket.packetType;

            if (sentPackets.ContainsKey(packetType))
            {
                if (sentPackets[packetType].ContainsKey(sentCriticalPacketEvent.netPacket.packetId))
                {
                    NetBananaConsole.Log("Sending already saved packet. Are you sure whatever it is that you are sending is worth it?");
                }
                else
                {
                    sentPackets[packetType].Add(sentCriticalPacketEvent.netPacket.packetId, sentCriticalPacketEvent.netPacket);
                }
            }
            else
            {
                sentPackets.Add(packetType, new Dictionary<uint, NetworkPacket>());
                sentPackets[packetType].Add(sentCriticalPacketEvent.netPacket.packetId, sentCriticalPacketEvent.netPacket);
            }
        }

        private void HandleReceiveAcknowledge(in ReceivedAcknowledgeCriticalPacketEvent receivedAcknowledgeCriticalPacketEvent)
        {
            NetBananaConsole.Log("Handling acknowledgement packet");
            PacketType receivedPacketType = receivedAcknowledgeCriticalPacketEvent.packetType;

            if (sentPackets.ContainsKey(receivedPacketType))
            {
                if (sentPackets[receivedPacketType].ContainsKey(receivedAcknowledgeCriticalPacketEvent.packetID))
                {
                    NetBananaConsole.Log("Deleted saved important sortable packet");
                    sentPackets[receivedPacketType].Remove(receivedAcknowledgeCriticalPacketEvent.packetID);
                }
            }
        }

        public void HandleReceive(in ReceivedCriticalPacketEvent receivedCriticalPacketEvent)
        {
            NetBananaConsole.Log("Handling critical packet");

            bool newEntry = false;
            bool executeFlag = false;

            PacketType packetType = receivedCriticalPacketEvent.netPacket.packetType;

            if (!lastPacketIds.ContainsKey(packetType))
            {
                lastPacketIds.Add(receivedCriticalPacketEvent.netPacket.packetType, receivedCriticalPacketEvent.netPacket.packetId);
                newEntry = true;
            }


            if (lastPacketIds[packetType] < receivedCriticalPacketEvent.netPacket.packetId || newEntry)
            {

                if ((lastPacketIds[packetType] + 1) == receivedCriticalPacketEvent.netPacket.packetId || newEntry)
                {
                    executeFlag = true;
                }
                else
                {
                    if (!toExecutePackets.ContainsKey(packetType))
                    {
                        toExecutePackets.Add(packetType, new SortedDictionary<uint, NetworkPacket>());
                    }

                    if (toExecutePackets[packetType].ContainsKey(receivedCriticalPacketEvent.netPacket.packetId))
                    {
                        NetBananaConsole.Log("This packet was already saved");
                    }
                    else
                    {
                        toExecutePackets[packetType].Add(receivedCriticalPacketEvent.netPacket.packetId, receivedCriticalPacketEvent.netPacket);
                    }
                }
            }

            //EventBus.Raise<SendAcknowledgeCriticalPacketEvent>(receivedCriticalPacketEvent.netPacket);

            if (executeFlag)
            {
                SavePacket(receivedCriticalPacketEvent.netPacket);
                EventBus.Raise<ExecuteCriticalPacketEvent>(receivedCriticalPacketEvent.netPacket);
                lastPacketIds[packetType] = receivedCriticalPacketEvent.netPacket.packetId;
                ExecutePendingPackets(packetType);
            }

        }

        private void ExecutePendingPackets(PacketType packetType)
        {
            if (toExecutePackets.ContainsKey(packetType))
            {
                SortedDictionary<uint, NetworkPacket> dictionary = toExecutePackets[packetType];

                foreach (KeyValuePair<uint, NetworkPacket> item in dictionary)
                {
                    EventBus.Raise<ExecuteImportantSortablePacketEvent>(item.Value);
                    lastPacketIds[packetType] = item.Key;
                }

                toExecutePackets[packetType].Clear();
                toExecutePackets.Remove(packetType);
            }
        }

        private void SavePacket(NetworkPacket packet)
        {
            if (!savedPackets.ContainsKey(packet.packetType))
            {
                savedPackets.Add(packet.packetType, new Dictionary<uint, NetworkPacket>());
                savedPackets[packet.packetType].Add(packet.packetId, packet);
            }
            else
            {
                if (!savedPackets[packet.packetType].ContainsKey(packet.packetId))
                {
                    savedPackets[packet.packetType].Add(packet.packetId, packet);
                }
                else
                {
                    NetBananaConsole.Log("Critical Packet already saved");
                }
            }
        }
    }
}
