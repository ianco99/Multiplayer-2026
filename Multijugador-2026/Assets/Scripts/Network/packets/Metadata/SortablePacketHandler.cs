using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using Network.Events;
using Network.interfaces;
using Network.Packets;
using UnityEngine;

namespace Network.Packets
{
    internal class SortablePacketHandler : MetadataHandler
    {
        Dictionary<int, Client> _clients => ServiceProvider.Instance.GetService<NetworkService>()._connections;

        Dictionary<int, Dictionary<PacketType, uint>> _receivedTypesIds =
            new Dictionary<int, Dictionary<PacketType, uint>>();

        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public SortablePacketHandler()
        {
            EventBus.Subscribe<ReceivedSortablePacketEvent>(Handle);
        }

        public void Handle(in ReceivedSortablePacketEvent receivePacketEvent)
        {
            Debug.Log("Handling sortable packet");
            
            uint packetId = receivePacketEvent.NetworkPacket.packetId;
            PacketType packetType = receivePacketEvent.NetworkPacket.packetType;
            int clientId = receivePacketEvent.senderId;

            try
            {
                if (_clients.ContainsKey(clientId))
                {
                    if (_receivedTypesIds.ContainsKey(clientId))
                    {
                        if (_receivedTypesIds[clientId].ContainsKey(packetType))
                        {
                            if (_receivedTypesIds[clientId][packetType] < packetId)
                            {
                                _receivedTypesIds[clientId][packetType] = packetId;
                                EventBus.Raise<ExecuteSortablePacketEvent>(receivePacketEvent.NetworkPacket);
                            }
                            else
                            {
                                Debug.Log("PACKET REJECTED. LAST MESSAGE ID: " +
                                          _receivedTypesIds[clientId][packetType] + " RECEIVED ID : " + packetId);
                            }
                        }
                        else
                        {
                            _receivedTypesIds[clientId].Add(packetType, packetId);
                            EventBus.Raise<ExecuteSortablePacketEvent>(receivePacketEvent.NetworkPacket);
                        }
                    }
                    else
                    {
                        _receivedTypesIds.Add(clientId, new Dictionary<PacketType, uint>());
                        _receivedTypesIds[clientId].Add(packetType, packetId);
                        EventBus.Raise<ExecuteSortablePacketEvent>(receivePacketEvent.NetworkPacket);
                    }
                }
                else
                {
                    throw new MissingComponentException("Client is not registered through Handshake!");
                }
            }
            catch (System.Exception)
            {
                throw;
            }

        }
    }
}