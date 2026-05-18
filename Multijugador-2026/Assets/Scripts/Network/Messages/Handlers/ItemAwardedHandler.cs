using System.Net;
using Gameplay;
using Network.Messages.Handlers;

public class ItemAwardedHandler : IMessageHandler
{
    public void Handle(IMessage message, IPEndPoint ip)
    {
        NetItemAwarded msg = (NetItemAwarded)message;
        LocalInventory inventory = LocalInventory.Instance;
        if (inventory != null)
            inventory.SetItem(msg.itemType);
    }
}
