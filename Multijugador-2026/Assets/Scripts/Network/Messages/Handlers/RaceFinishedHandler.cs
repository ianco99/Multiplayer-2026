using System.Net;
using Gameplay;
using Network.Messages.Handlers;

public class RaceFinishedHandler : IMessageHandler
{
    public void Handle(IMessage message, IPEndPoint ip)
    {
        NetRaceFinished msg = (NetRaceFinished)message;
        RaceHud hud = RaceHud.Instance;
        if (hud != null)
            hud.OnRaceFinished(msg.winnerCarNetworkId);
    }
}
