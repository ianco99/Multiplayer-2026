using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Messages;
using UnityEngine;

namespace Game.Net
{
    public sealed class ServerChatRelay : MonoBehaviour
    {
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        private void Start()
        {
            EventBus.Subscribe<ProcessPacketEvent<NetGameplayTest>>(OnGameplayTestReceived);
        }

        private void OnDestroy()
        {
            if (!ServiceProvider.Instance.ContainsService<EventBus>())
                return;

            EventBus.UnSubscribe<ProcessPacketEvent<NetGameplayTest>>(OnGameplayTestReceived);
        }

        private void OnGameplayTestReceived(in ProcessPacketEvent<NetGameplayTest> callback)
        {
            if (!NetworkService.IsServer || NetworkService.IsRelayMode)
                return;

            NetworkService.RelayGameplayTest(callback.packet.packetMetadata, callback.packet.clientId, callback.message.text);
        }
    }
}
