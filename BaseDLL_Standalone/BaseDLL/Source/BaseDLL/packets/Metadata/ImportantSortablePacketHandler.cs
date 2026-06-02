using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.interfaces;

namespace NetBanana.Packets
{
    internal class ImportantSortablePacketHandler : MetadataHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        Dictionary<PacketType, Dictionary<uint, NetworkPacket>> sentPackets = new Dictionary<PacketType, Dictionary<uint, NetworkPacket>>();
        Dictionary<int, Dictionary<PacketType, uint>> lastPacketIds = new Dictionary<int, Dictionary<PacketType, uint>>();

        Dictionary<int, SortedDictionary<PacketType, SortedDictionary<uint, NetworkPacket>>> toExecutePackets = new Dictionary<int, SortedDictionary<PacketType, SortedDictionary<uint, NetworkPacket>>>();


        public ImportantSortablePacketHandler()
        {
            EventBus.Subscribe<ReceivedImportantSortablePacketEvent>(HandleReceive);
            EventBus.Subscribe<SendAcknowledgeImportantSortablePacketEvent>(HandleReceiveAcknowledge);
            EventBus.Subscribe<SentImportantSortablePacketEvent>(HandleSend);
        }

        public override void Teardown()
        {
            EventBus.UnSubscribe<ReceivedImportantSortablePacketEvent>(HandleReceive);
            EventBus.UnSubscribe<SendAcknowledgeImportantSortablePacketEvent>(HandleReceiveAcknowledge);
            EventBus.UnSubscribe<SentImportantSortablePacketEvent>(HandleSend);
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
            int packetClientId = receivedImportantSortablePacket.netPacket.clientId;


            if (!lastPacketIds.ContainsKey(packetClientId))
                lastPacketIds.Add(packetClientId, new Dictionary<PacketType, uint>());

            if (!lastPacketIds[packetClientId].ContainsKey(packetType))
            {
                lastPacketIds[packetClientId].Add(receivedImportantSortablePacket.netPacket.packetType, receivedImportantSortablePacket.netPacket.packetId);
                newEntry = true;
            }

            if (lastPacketIds[packetClientId][packetType] < receivedImportantSortablePacket.netPacket.packetId || newEntry)
            {
                acknowledgeFlag = true;

                if ((lastPacketIds[packetClientId][packetType] + 1) == receivedImportantSortablePacket.netPacket.packetId || newEntry)
                {
                    executeFlag = true;
                }
                else
                {
                    if (!toExecutePackets.ContainsKey(packetClientId))
                        toExecutePackets.Add(packetClientId, new SortedDictionary<PacketType, SortedDictionary<uint, NetworkPacket>>());

                    if (!toExecutePackets[packetClientId].ContainsKey(packetType))
                    {
                        toExecutePackets[packetClientId].Add(packetType, new SortedDictionary<uint, NetworkPacket>());
                    }

                    if (toExecutePackets[packetClientId][packetType].ContainsKey(receivedImportantSortablePacket.netPacket.packetId))
                    {
                        NetBananaConsole.Log("This packet was already saved");
                    }
                    else
                    {
                        toExecutePackets[packetClientId][packetType].Add(receivedImportantSortablePacket.netPacket.packetId, receivedImportantSortablePacket.netPacket);
                    }
                }
            }

            if (acknowledgeFlag)
            {
                EventBus.Raise<SendAcknowledgeImportantSortablePacketEvent>(receivedImportantSortablePacket.netPacket.packetType, receivedImportantSortablePacket.netPacket.packetId, receivedImportantSortablePacket.netPacket.clientId);
            }
            if (executeFlag)
            {
                EventBus.Raise<ExecutePacketEvent>(receivedImportantSortablePacket.netPacket, receivedImportantSortablePacket.address, receivedImportantSortablePacket.port);
                lastPacketIds[packetClientId][packetType] = receivedImportantSortablePacket.netPacket.packetId;
                ExecutePendingPackets(packetClientId, packetType);
            }

        }

        private void ExecutePendingPackets(int packetClientId, PacketType packetType)
        {
            if (toExecutePackets.ContainsKey(packetClientId))
            {
                if (toExecutePackets[packetClientId].ContainsKey(packetType))
                {

                    SortedDictionary<uint, NetworkPacket> dictionary = toExecutePackets[packetClientId][packetType];

                    foreach (KeyValuePair<uint, NetworkPacket> item in dictionary)
                    {

                        EventBus.Raise<ExecutePacketEvent>(item.Value, NetworkService.Connections[packetClientId].ipEndPoint.Address.GetAddressBytes(), NetworkService.Connections[packetClientId].ipEndPoint.Port);
                        lastPacketIds[item.Value.clientId][packetType] = item.Key;
                    }

                    toExecutePackets[packetClientId][packetType].Clear();
                    toExecutePackets[packetClientId].Remove(packetType);
                }
            }
        }
    }
}
