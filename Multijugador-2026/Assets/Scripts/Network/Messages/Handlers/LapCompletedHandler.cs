using System.Net;
using Gameplay;
using ianco99.ToolBox.Services;
using Network.Messages.Handlers;

public class LapCompletedHandler : IMessageHandler
{
    public void Handle(IMessage message, IPEndPoint ip)
    {
        NetLapCompleted msg = (NetLapCompleted)message;
        RaceHud hud = RaceHud.Instance;
        if (hud != null)
            hud.OnLapCompleted(msg.carNetworkId, msg.newLapCount);
    }
}
