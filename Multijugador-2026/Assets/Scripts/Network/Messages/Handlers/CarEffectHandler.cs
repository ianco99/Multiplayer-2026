using System.Net;
using Gameplay;
using ianco99.ToolBox.Services;
using Network;
using Network.BaseDLL;
using Network.Messages.Handlers;

public class CarEffectHandler : IMessageHandler
{
    NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();

    public void Handle(IMessage message, IPEndPoint ip)
    {
        NetCarEffect msg = (NetCarEffect)message;

        if (!NetworkFactory.TryGet(msg.targetCarNetworkId, out INetworkObject obj)) return;
        NetPlayerCar car = obj as NetPlayerCar;
        if (car == null) return;
        car.ApplyEffect(msg.effectType, msg.duration);
    }
}
