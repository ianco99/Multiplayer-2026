using System;
using System.Net;
using ianco99.ToolBox.Services;
using Network;
using Network.BaseDLL;
using Network.Messages.Handlers;
using UnityEngine;

public class RaceStartHandler : IMessageHandler
{
    NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
    NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();

    public void Handle(IMessage message, IPEndPoint ip)
    {
        if (NetworkService.IsServer) return;
        Debug.LogError("[RaceStartHandler] Received race start → sending SpawnRequest for car");
        NetworkFactory.RequestSpawn(1, Array.Empty<byte>());
    }
}
