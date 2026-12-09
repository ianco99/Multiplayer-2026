using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Connections;
using NetBanana.Disconnects.Events;
using NetBanana.Logs;
using NetBanana.Messages.ArchitecturalTypes;
using NetBanana.Packets;

namespace NetBanana.Messages.Handlers
{
    internal sealed class DisconnectTimeoutHandler : IMessageHandler
    {
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private readonly NetDisconnectTimeout message = new NetDisconnectTimeout();

        public void Handle(Peer peer, NetworkPacket packet)
        {
            message.LoadData(packet.Payload);
            NetBananaConsole.Log($"Client {message.TimedOutClientID} disconnected abruptly");
            EventBus.Raise<RemotePeerTimedOutEvent>(message.TimedOutClientID);
        }
    }
}
