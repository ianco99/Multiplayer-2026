using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Mono.Cecil.Cil;
using NetBanana.Logs;
using Network.Events;
using Network.interfaces;
using Network.Packets;
using System.Collections.Generic;

namespace Network.Packets
{
    internal class ImportantSortablePacketHandler : MetadataHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        Dictionary<PacketType, Dictionary<uint, NetworkPacket>> sentPackets = new Dictionary<PacketType, Dictionary<uint, NetworkPacket>>();
        Dictionary<int, Dictionary<PacketType, uint>> lastPacketIds = new Dictionary<int, Dictionary<PacketType, uint>>();

        SortedDictionary<PacketType, SortedDictionary<uint, NetworkPacket>> toExecutePackets = new SortedDictionary<PacketType, SortedDictionary<uint, NetworkPacket>>();


        public ImportantSortablePacketHandler()
        {
            EventBus.Subscribe<ReceivedImportantSortablePacketEvent>(HandleReceive);
            EventBus.Subscribe<SendAcknowledgeImportantSortablePacketEvent>(HandleReceiveAcknowledge);
            EventBus.Subscribe<SentImportantSortablePacketEvent>(HandleSend);
        }

        private void HandleSend(in SentImportantSortablePacketEvent sentImportantSortablePacket)
        {
            PacketType packetType = sentImportantSortablePacket.netPacket.packetType;

            if (sentPackets.ContainsKey(packetType))
            {
                if (sentPackets[packetType].ContainsKey(sentImportantSortablePacket.netPacket.packetId))
                {
                    NetBananaConsole.Log("Sending already saved packet. Are you sure whatever it is that you are sending is worth it?");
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

        private void HandleReceiveAcknowledge(in SendAcknowledgeImportantSortablePacketEvent sendAcknowledgeImportantSortablePacket)
        {
            NetBananaConsole.Log("Handling acknowledgement packet");
            PacketType receivedPacketType = sendAcknowledgeImportantSortablePacket.packetType;

            if (sentPackets.ContainsKey(receivedPacketType))
            {
                if (sentPackets[receivedPacketType].ContainsKey(sendAcknowledgeImportantSortablePacket.packetID))
                {
                    NetBananaConsole.Log("Deleted saved important sortable packet");
                    sentPackets[receivedPacketType].Remove(sendAcknowledgeImportantSortablePacket.packetID);
                }
            }
        }

        public void HandleReceive(in ReceivedImportantSortablePacketEvent receivedImportantSortablePacket)
        {
            NetBananaConsole.Log("Handling important-sortable packet");

            bool newEntry = false;
            bool acknowledgeFlag = false;
            bool executeFlag = false;

            PacketType packetType = receivedImportantSortablePacket.netPacket.packetType;
            int packetClient = receivedImportantSortablePacket.netPacket.clientId;


            if (!lastPacketIds.ContainsKey(packetClient))
                lastPacketIds.Add(packetClient, new Dictionary<PacketType, uint>());

            if (!lastPacketIds[packetClient].ContainsKey(packetType))
            {
                lastPacketIds[packetClient].Add(receivedImportantSortablePacket.netPacket.packetType, receivedImportantSortablePacket.netPacket.packetId);
                newEntry = true;
            }

            if (lastPacketIds[packetClient][packetType] < receivedImportantSortablePacket.netPacket.packetId || newEntry)
            {
                acknowledgeFlag = true;

                if ((lastPacketIds[packetClient][packetType] + 1) == receivedImportantSortablePacket.netPacket.packetId || newEntry)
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
                        NetBananaConsole.Log("This packet was already saved");
                    }
                    else
                    {
                        toExecutePackets[packetType].Add(receivedImportantSortablePacket.netPacket.packetId, receivedImportantSortablePacket.netPacket);
                    }
                }
            }

            if (acknowledgeFlag)
            {
                EventBus.Raise<SendAcknowledgeImportantSortablePacketEvent>(receivedImportantSortablePacket.netPacket.packetType, receivedImportantSortablePacket.netPacket.packetId, receivedImportantSortablePacket.netPacket.clientId);
            }
            if (executeFlag)
            {
                EventBus.Raise<ExecuteImportantSortablePacketEvent>(receivedImportantSortablePacket.netPacket);
                lastPacketIds[packetClient][packetType] = receivedImportantSortablePacket.netPacket.packetId;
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
                    lastPacketIds[item.Value.clientId][packetType] = item.Key;
                }

                toExecutePackets[packetType].Clear();
                toExecutePackets.Remove(packetType);
            }
        }
    }
}
