using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.interfaces;
using NetBanana.Packets;
using System.Collections.Generic;
using System.Data;

namespace NetBanana.Packets
{
    internal class SortablePacketHandler : MetadataHandler
    {
        Dictionary<int, Client> _clients => ServiceProvider.Instance.GetService<NetworkService>().Connections;

        Dictionary<int, Dictionary<PacketType, uint>> _receivedTypesIds =
            new Dictionary<int, Dictionary<PacketType, uint>>();

        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public SortablePacketHandler()
        {
            EventBus.Subscribe<ReceivedSortablePacketEvent>(Handle);
        }

        public override void Teardown()
        {
            EventBus.UnSubscribe<ReceivedSortablePacketEvent>(Handle);
        }

        public void Handle(in ReceivedSortablePacketEvent receivePacketEvent)
        {
            NetBananaConsole.Log("Handling sortable packet");
            
            uint packetId = receivePacketEvent.NetworkPacket.packetId;
            PacketType packetType = receivePacketEvent.NetworkPacket.packetType;
            int clientId = receivePacketEvent.NetworkPacket.clientId;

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
                                EventBus.Raise<ExecutePacketEvent>(receivePacketEvent.NetworkPacket, receivePacketEvent.address, receivePacketEvent.port);
                            }
                            else
                            {
                                NetBananaConsole.Log("PACKET REJECTED. LAST MESSAGE ID: " +
                                          _receivedTypesIds[clientId][packetType] + " RECEIVED ID : " + packetId);
                            }
                        }
                        else
                        {
                            _receivedTypesIds[clientId].Add(packetType, packetId);
                            EventBus.Raise<ExecutePacketEvent>(receivePacketEvent.NetworkPacket, receivePacketEvent.address, receivePacketEvent.port);
                        }
                    }
                    else
                    {
                        _receivedTypesIds.Add(clientId, new Dictionary<PacketType, uint>());
                        _receivedTypesIds[clientId].Add(packetType, packetId);
                        EventBus.Raise<ExecutePacketEvent>(receivePacketEvent.NetworkPacket, receivePacketEvent.address, receivePacketEvent.port);
                    }
                }
                else
                {
                    throw new MissingPrimaryKeyException("Client is not registered through Handshake!");
                }
            }
            catch (System.Exception)
            {
                throw;
            }

        }
    }
}