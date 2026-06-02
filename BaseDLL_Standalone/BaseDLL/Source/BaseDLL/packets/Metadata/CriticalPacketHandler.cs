using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.Events;
using NetBanana.interfaces;
using System;
using System.Collections.Generic;
using System.Net;
using NetBanana.BaseDLL;

namespace NetBanana.Packets
{
    internal class CriticalPacketHandler : MetadataHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        
        PacketRegistry sentPackets = new PacketRegistry();
        Dictionary<int, Dictionary<PacketType, uint>> lastPacketIds = new Dictionary<int, Dictionary<PacketType, uint>>();
        Dictionary<string, Dictionary<PacketType, uint>> firstPacketLastIds = new Dictionary<string, Dictionary<PacketType, uint>>();

        Dictionary<int, Dictionary<PacketType, SortedDictionary<uint, NetworkPacket>>> toExecutePackets = new Dictionary<int, Dictionary<PacketType, SortedDictionary<uint, NetworkPacket>>>();

        PacketRegistry savedPackets = new PacketRegistry();

        public CriticalPacketHandler()
        {
            EventBus.Subscribe<ReceivedFirstCriticalPacketEvent>(HandleFirstReceive);
            EventBus.Subscribe<ReceivedCriticalPacketEvent>(HandleReceive);
            EventBus.Subscribe<ReceivedAcknowledgeCriticalPacketEvent>(HandleReceiveAcknowledge);
            EventBus.Subscribe<SentCriticalPacketEvent>(HandleSend);
        }

        public override void Teardown()
        {
            EventBus.UnSubscribe<ReceivedFirstCriticalPacketEvent>(HandleFirstReceive);
            EventBus.UnSubscribe<ReceivedCriticalPacketEvent>(HandleReceive);
            EventBus.UnSubscribe<ReceivedAcknowledgeCriticalPacketEvent>(HandleReceiveAcknowledge);
            EventBus.UnSubscribe<SentCriticalPacketEvent>(HandleSend);
        }

        private void HandleFirstReceive(in ReceivedFirstCriticalPacketEvent receivedCriticalPacketEvent)
        {
            NetBananaConsole.Error("Handling critical packet");

            bool newEntry = false;
            bool executeFlag = false;

            PacketType packetType = receivedCriticalPacketEvent.netPacket.packetType;
            int clientId = receivedCriticalPacketEvent.netPacket.clientId;
            string senderKey = new IPAddress(receivedCriticalPacketEvent.address) + ":" + receivedCriticalPacketEvent.port;

            if (!firstPacketLastIds.ContainsKey(senderKey))
            {
                firstPacketLastIds.Add(senderKey, new Dictionary<PacketType, uint>());
            }

            if (!firstPacketLastIds[senderKey].ContainsKey(packetType))
            {
                firstPacketLastIds[senderKey].Add(packetType, receivedCriticalPacketEvent.netPacket.packetId);
                newEntry = true;
            }

            if (firstPacketLastIds[senderKey][packetType] < receivedCriticalPacketEvent.netPacket.packetId || newEntry)
            {
                if ((firstPacketLastIds[senderKey][packetType] + 1) == receivedCriticalPacketEvent.netPacket.packetId || newEntry)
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

                    if (!toExecutePackets[clientId][packetType].ContainsKey(receivedCriticalPacketEvent.netPacket.packetId))
                    {
                        toExecutePackets[clientId][packetType].Add(receivedCriticalPacketEvent.netPacket.packetId, receivedCriticalPacketEvent.netPacket);
                    }
                }
            }

            //EventBus.Raise<SendAcknowledgeFirstCriticalPacketEvent>(receivedCriticalPacketEvent.netPacket, receivedCriticalPacketEvent.address, receivedCriticalPacketEvent.port);

            if (executeFlag)
            {
                SavePacket(receivedCriticalPacketEvent.netPacket);
                EventBus.Raise<ExecutePacketEvent>(receivedCriticalPacketEvent.netPacket, receivedCriticalPacketEvent.address, receivedCriticalPacketEvent.port);
                firstPacketLastIds[senderKey][packetType] = receivedCriticalPacketEvent.netPacket.packetId;
                ExecutePendingPackets(clientId, packetType);
            }
            else
            {
                NetBananaConsole.Error($"CRITICAL FIRST DROPPED sender={senderKey} type={packetType} packetId={receivedCriticalPacketEvent.netPacket.packetId} lastId={firstPacketLastIds[senderKey][packetType]}");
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
            bool buffered = false;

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

                    buffered = true;
                }
            }

            //EventBus.Raise<SendAcknowledgeCriticalPacketEvent>(receivedCriticalPacketEvent.netPacket);

            if (executeFlag)
            {
                SavePacket(receivedCriticalPacketEvent.netPacket);
                EventBus.Raise<ExecutePacketEvent>(receivedCriticalPacketEvent.netPacket, receivedCriticalPacketEvent.address, receivedCriticalPacketEvent.port);
                lastPacketIds[clientId][packetType] = receivedCriticalPacketEvent.netPacket.packetId;
                ExecutePendingPackets(clientId, packetType);
            }
            else if (buffered)
            {
                NetBananaConsole.Error($"CRITICAL WAITING type={packetType} clientId={clientId} missing earlier packet, saved id={receivedCriticalPacketEvent.netPacket.packetId} to execute later (need id={lastPacketIds[clientId][packetType] + 1} next, lastId={lastPacketIds[clientId][packetType]})");
            }
            else
            {
                NetBananaConsole.Error($"CRITICAL DROPPED type={packetType} clientId={clientId} packetId={receivedCriticalPacketEvent.netPacket.packetId} already processed (lastId={lastPacketIds[clientId][packetType]})");
            }

        }

        private void ExecutePendingPackets(int clientId, PacketType packetType)
        {
            if (toExecutePackets.ContainsKey(clientId) && toExecutePackets[clientId].ContainsKey(packetType))
            {
                SortedDictionary<uint, NetworkPacket> dictionary = toExecutePackets[clientId][packetType];

                foreach (KeyValuePair<uint, NetworkPacket> item in dictionary)
                {
                    EventBus.Raise<ExecutePacketEvent>(item.Value, NetworkService.Connections[clientId].ipEndPoint.Address.GetAddressBytes(), NetworkService.Connections[clientId].ipEndPoint.Port);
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
