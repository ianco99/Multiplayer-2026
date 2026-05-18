using System;
using System.Net;
using Gameplay;
using ianco99.ToolBox.Services;
using Network;
using Network.BaseDLL;
using Network.Messages.Handlers;
using UnityEngine;

public class UseItemHandler : IMessageHandler
{
    NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
    NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
    ServerManager ServerManager => ServiceProvider.Instance.GetService<ServerManager>();

    public void Handle(IMessage message, IPEndPoint ip)
    {
        if (!NetworkService.IsServer) return;

        NetUseItem msg = (NetUseItem)message;

        int senderClientId = 0;
        ServerManager._ipToId.TryGetValue(ip, out senderClientId);

        if (!LocalInventory.ServerHasItem(senderClientId)) return;
        LocalInventory.ServerClearItem(senderClientId);

        Vector3 pos = new Vector3(msg.posX, msg.posY, msg.posZ);
        Quaternion rot = Quaternion.Euler(0f, msg.yaw, 0f);

        byte[] state = SerializeSpawnState(pos, rot, senderClientId);

        if (msg.itemType == 0)
            NetworkFactory.ServerSpawn(3, -1, state);
        else if (msg.itemType == 1)
            NetworkFactory.ServerSpawn(4, -1, state);
        else if (msg.itemType == 2)
            NetworkFactory.ServerSpawn(5, senderClientId, state);
    }

    private byte[] SerializeSpawnState(Vector3 pos, Quaternion rot, int ownerClientId)
    {
        System.Collections.Generic.List<byte> data = new System.Collections.Generic.List<byte>();
        data.AddRange(BitConverter.GetBytes(pos.x));
        data.AddRange(BitConverter.GetBytes(pos.y));
        data.AddRange(BitConverter.GetBytes(pos.z));
        data.AddRange(BitConverter.GetBytes(rot.eulerAngles.y));
        data.AddRange(BitConverter.GetBytes(ownerClientId));
        return data.ToArray();
    }
}
