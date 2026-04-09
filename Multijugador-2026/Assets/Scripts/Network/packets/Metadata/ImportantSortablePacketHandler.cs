using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.interfaces;
using Network.Packets;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Network.packets
{
    internal class ImportantSortablePacketHandler : IMetadataHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        Dictionary<PacketType, Dictionary<uint, NetworkPacket>> sentPackets = new Dictionary<PacketType, Dictionary<uint, NetworkPacket>>();
        Dictionary<PacketType, Dictionary<uint, NetworkPacket>> receivedPackets = new Dictionary<PacketType, Dictionary<uint, NetworkPacket>>();
        Dictionary<PacketType, uint> lastPacketIds = new Dictionary<PacketType, uint>();

        SortedDictionary<PacketType, SortedDictionary<uint, NetworkPacket>> toExecutePackets = new SortedDictionary<PacketType, SortedDictionary<uint, NetworkPacket>>();


        public ImportantSortablePacketHandler()
        {
            EventBus.Subscribe<ReceivedImportantSortablePacketEvent>(HandleReceive);
            EventBus.Subscribe<AcknowledgeImportantSortablePacketEvent>(HandleReceiveAcknowledge);
            EventBus.Subscribe<SentImportantSortablePacketEvent>(HandleSend);
        }

        private void HandleSend(in SentImportantSortablePacketEvent sentImportantSortablePacket)
        {
            PacketType packetType = sentImportantSortablePacket.netPacket.packetType;

            if (sentPackets.ContainsKey(packetType))
            {
                if (sentPackets[packetType].ContainsKey(sentImportantSortablePacket.netPacket.packetId))
                {
                    Debug.Log("Sending already saved packet. Are you sure whatever it is that you are sending is worth it?");
                }
                else
                {
                    sentPackets[packetType].Add(sentImportantSortablePacket.netPacket.packetId, sentImportantSortablePacket.netPacket);
                }
            }
            else
            {
                sentPackets.Add(packetType, new Dictionary<uint, NetworkPacket>());
                sentPackets[packetType].Add(sentImportantSortablePacket.netPacket.packetId, sentImportantSortablePacket.netPacket);
            }
        }

        private void HandleReceiveAcknowledge(in AcknowledgeImportantSortablePacketEvent acknowledgeImportantSortablePacket)
        {
            Debug.Log("Handling acknowledgement packet");
            PacketType receivedPacketType = acknowledgeImportantSortablePacket.packetType;

            if (sentPackets.ContainsKey(receivedPacketType))
            {
                if (sentPackets[receivedPacketType].ContainsKey(acknowledgeImportantSortablePacket.packetID))
                {
                    Debug.Log("Deleted saved important sortable packet");
                    sentPackets[receivedPacketType].Remove(acknowledgeImportantSortablePacket.packetID);
                }
            }
        }

        public void HandleReceive(in ReceivedImportantSortablePacketEvent receivedImportantSortablePacket)
        {
            Debug.Log("Handling important-sortable packet");

            bool newEntry = false;
            bool acknowledgeFlag = false;
            bool executeFlag = false;

            PacketType packetType = receivedImportantSortablePacket.netPacket.packetType;

            if (!lastPacketIds.ContainsKey(packetType))
            {
                lastPacketIds.Add(receivedImportantSortablePacket.netPacket.packetType, receivedImportantSortablePacket.netPacket.packetId);
                newEntry = true;
            }

            if (lastPacketIds[packetType] < receivedImportantSortablePacket.netPacket.packetId || newEntry)
            {
                acknowledgeFlag = true;

                if ((lastPacketIds[packetType] + 1) == receivedImportantSortablePacket.netPacket.packetId || newEntry)
                {
                    executeFlag = true;

                }
                else
                {
                    if (!toExecutePackets.ContainsKey(packetType))
                    {
                        toExecutePackets.Add(packetType, new SortedDictionary<uint, NetworkPacket>());
                    }

                    if (toExecutePackets[packetType].ContainsKey(receivedImportantSortablePacket.netPacket.packetId))
                    {
                        Debug.Log("This packet was already saved");
                    }
                    else
                    {
                        toExecutePackets[packetType].Add(receivedImportantSortablePacket.netPacket.packetId, receivedImportantSortablePacket.netPacket);
                    }
                }
            }

            if (acknowledgeFlag)
            {
                EventBus.Raise<AcknowledgeImportantSortablePacketEvent>(receivedImportantSortablePacket.netPacket.packetType, receivedImportantSortablePacket.netPacket.packetId, receivedImportantSortablePacket.netPacket.clientId);
            }
            if (executeFlag)
            {
                EventBus.Raise<ExecuteImportantSortablePacketEvent>(receivedImportantSortablePacket.netPacket);
                lastPacketIds[packetType] = receivedImportantSortablePacket.netPacket.packetId;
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
    }
}
