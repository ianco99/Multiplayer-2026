using System;
using System.Net;
using System.Numerics;
using BaseDLL.Source.BaseDLL;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Entities;
using NetBanana.Messages;
using NetBanana.Packets;

namespace NetBanana.Messages.Handlers
{
    public class SpawnRequestHandler : IMessageHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        NetworkEntityFactory NetworkEntityFactory => ServiceProvider.Instance.GetService<NetworkEntityFactory>();
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        public static Func<NetSpawnRequest, int, string> ValidateSpawn;

        public SpawnRequestHandler()
        {
            EventBus.Subscribe<NetworkEntityCreatedEvent>(HandleNetworkEntityCreated);
        }

        public void Handle(IMessage message, IPEndPoint ip)
        {
            if (!NetworkService.IsServer)
                return;

            int senderClientId = NetworkService.CurrentlyHandlingPacket.clientId;
            NetSpawnRequest request = (NetSpawnRequest)message;

            if (NetworkService.AuthorityMode == NetworkAuthorityMode.ServerAuthoritative)
            {
                NetworkService.RejectCommand(request.TypeId, "Spawns are decided by the server", senderClientId);
                return;
            }

            if (ValidateSpawn != null)
            {
                string denialReason = ValidateSpawn(request, senderClientId);

                if (denialReason != null)
                {
                    NetworkService.RejectCommand(request.TypeId, denialReason, senderClientId);
                    return;
                }
            }

            NetworkEntityFactory.CreateInstance(request.TypeId, request.SpawnPosition, request.SpawnRotation, senderClientId);
        }

        private void HandleNetworkEntityCreated(in NetworkEntityCreatedEvent networkEntityCreatedEvent)
        {
            NetworkService.SpawnApprovalPacket(networkEntityCreatedEvent.networkEntityTypeId,
                networkEntityCreatedEvent.networkEntityInstanceId,
                networkEntityCreatedEvent.networkEntityOwnerId,
                networkEntityCreatedEvent.position,
                networkEntityCreatedEvent.rotation);
        }
    }
}
