using System.Runtime.CompilerServices;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Authority;
using NetBanana.Factory;
using NetBanana.Packets;
using NetBanana.RPC;
using NetBanana.Sync;
using Shooter.Architecture.Events;

namespace Shooter.Architecture.Models
{
    [NetworkObject(NetworkTypeIDs.POWER_UP)]
    public sealed class PowerUpModel
    {
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkAuthorityRegistry NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthorityRegistry>();
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();

        [Net(0, PacketMetadata.ImportantSortable)] private float positionX;
        [Net(1, PacketMetadata.ImportantSortable)] private float positionY;
        [Net(2, PacketMetadata.ImportantSortable)] private float positionZ;
        [Net(3, PacketMetadata.Simple)] private int respawnSecondsLeft;
        [Net(4, PacketMetadata.ImportantSortable)] private int activationCount;
        [Net(10, PacketMetadata.ImportantSortable)] private bool isActive;

        public float PositionX => positionX;
        public float PositionY => positionY;
        public float PositionZ => positionZ;
        public int RespawnSecondsLeft => respawnSecondsLeft;
        public int ActivationCount => activationCount;
        public bool IsActive => isActive;

        public void Activate(float positionX, float positionY, float positionZ)
        {
            this.positionX = positionX;
            this.positionY = positionY;
            this.positionZ = positionZ;
            respawnSecondsLeft = 0;
            activationCount++;
            isActive = true;
        }

        public void Deactivate(int respawnSecondsLeft)
        {
            this.respawnSecondsLeft = respawnSecondsLeft;
            isActive = false;
        }

        public void SetRespawnSecondsLeft(int respawnSecondsLeft)
        {
            this.respawnSecondsLeft = respawnSecondsLeft;
        }

        [RPC(0, RPCTarget.Authority, PacketMetadata.ImportantSortable)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void RequestPickup(uint pickerNetworkID, int seenActivationCount)
        {
            if (NetworkFactory.TryGetNetworkID(this, out uint networkID))
                EventBus.Raise<PowerUpPickupRequestedEvent>(networkID, pickerNetworkID, NetworkAuthority.InvokingClientID, seenActivationCount);
        }
    }
}
