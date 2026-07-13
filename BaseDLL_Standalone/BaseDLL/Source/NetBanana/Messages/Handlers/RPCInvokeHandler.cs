using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.Reflection.Events;
using System.Net;

namespace NetBanana.Messages.Handlers
{
    internal class RPCInvokeHandler : IMessageHandler
    {
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public void Handle(IMessage message, IPEndPoint ip)
        {
            NetRPCInvoke invoke = message as NetRPCInvoke;

            if (invoke == null)
            {
                NetBananaConsole.Error("RPC: received message was not a NetRPCInvoke");
                return;
            }

            NetBananaConsole.Log($"RPC: handling invoke id {invoke.RpcId}");

            EventBus.Raise<InvokeRPCEvent>(invoke.Path, invoke.RpcId, invoke.Args);
        }
    }
}
