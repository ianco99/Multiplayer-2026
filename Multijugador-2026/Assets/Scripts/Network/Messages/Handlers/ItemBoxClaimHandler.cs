using System;
using System.Net;
using Gameplay;
using ianco99.ToolBox.Services;
using Network;
using Network.BaseDLL;
using Network.Messages.Handlers;
using Network.Packets;
using UnityEngine;

public class ItemBoxClaimHandler : IMessageHandler
{
    NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
    NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
    ServerManager ServerManager => ServiceProvider.Instance.GetService<ServerManager>();

    public void Handle(IMessage message, IPEndPoint ip)
    {
        if (!NetworkService.IsServer) return;

        NetItemBoxClaim msg = (NetItemBoxClaim)message;

        if (!NetworkFactory.TryGet(msg.boxNetworkId, out INetworkObject boxObj)) return;
        NetItemBox box = boxObj as NetItemBox;
        if (box == null || !box.IsActive) return;

        int claimerClientId = 0;
        ServerManager._ipToId.TryGetValue(ip, out claimerClientId);

        int leaderId = LeaderTracker.Instance != null ? LeaderTracker.Instance.GetLeaderId() : -1;
        int itemType = PickItem(claimerClientId, leaderId);

        box.IsActive = false;
        NetworkFactory.ServerDespawn(msg.boxNetworkId);

        LocalInventory.ServerSetItem(claimerClientId, itemType);
        SendItemAwarded(claimerClientId, itemType);
    }

    private int PickItem(int claimerClientId, int leaderId)
    {
        bool isLeader = claimerClientId == leaderId;
        if (isLeader)
            return UnityEngine.Random.Range(0, 2);
        return UnityEngine.Random.Range(0, 3);
    }

    private void SendItemAwarded(int recipientClientId, int itemType)
    {
        NetItemAwarded msg = new NetItemAwarded();
        msg.itemType = itemType;
        byte[] payload = msg.Serialize();
        NetworkPacket packet = NetworkService.CustomPacket(
            new PacketType(NetItemAwarded.ID),
            PacketMetadata.Critical,
            recipientClientId,
            payload);
        if (NetworkService.Connections.TryGetValue(recipientClientId, out Client client) && client.ipEndPoint != null)
            NetworkService.SendToConnection(packet, client.ipEndPoint);
    }
}
