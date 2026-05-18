using System.Collections.Generic;
using System.Net;
using Gameplay;
using ianco99.ToolBox.Services;
using Network;
using UnityEngine;
using Network.BaseDLL;
using Network.Messages.Handlers;
using Network.Packets;
using NetBanana.Logs;

public class CarStateHandler : IMessageHandler
{
    NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
    NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
    ServerManager ServerManager => ServiceProvider.Instance.GetService<ServerManager>();

    private readonly HashSet<int> _loggedCars = new HashSet<int>();

    public void Handle(IMessage message, IPEndPoint ip)
    {
        NetCarState state = (NetCarState)message;

        if (NetworkService.IsServer)
        {
            int senderId = 0;
            ServerManager._ipToId.TryGetValue(ip, out senderId);

            if (NetworkFactory.TryGet(state.networkId, out INetworkObject obj))
            {
                CarNetworkData carData = obj as CarNetworkData;
                if (carData != null)
                {
                    carData.PosX = state.posX;
                    carData.PosY = state.posY;
                    carData.PosZ = state.posZ;
                    carData.Yaw = state.yaw;
                }
            }

            NetworkPacket relay = NetworkService.CustomPacket(
                new PacketType(NetCarState.ID),
                PacketMetadata.Simple,
                senderId,
                state.Serialize());
            NetworkService.BroadcastExcept(relay, senderId);
        }
        else
        {
            if (!NetworkFactory.TryGet(state.networkId, out INetworkObject obj))
            {
                NetBananaConsole.Error("Not obtaining car");
            }

            NetPlayerCar car = obj as NetPlayerCar;
            if (car == null) return;
            if (!_loggedCars.Contains(state.networkId))
            {
                _loggedCars.Add(state.networkId);
                Debug.LogError($"[CarStateHandler] First remote state for networkId={state.networkId}");
            }
            car.ApplyRemoteState(state);
        }
    }
}
