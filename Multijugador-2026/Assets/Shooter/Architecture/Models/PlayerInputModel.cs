using NetBanana.Authority;
using NetBanana.Factory;
using NetBanana.Packets;
using NetBanana.Sync;

namespace Shooter.Architecture.Models
{
    [NetworkObject(NetworkTypeIDs.PLAYER_INPUT)]
    [OwnerAuthority]
    public sealed class PlayerInputModel
    {
        [Net(0, PacketMetadata.Sortable)] private float moveX;
        [Net(1, PacketMetadata.Sortable)] private float moveZ;
        [Net(2, PacketMetadata.Sortable)] private float yaw;
        [Net(3, PacketMetadata.Sortable)] private float pitch;
        [Net(4)] private bool isFireHeld;
        [Net(5)] private int jumpSequence;
        [Net(6)] private int reloadSequence;
        [Net(7, PacketMetadata.ImportantSortable)] private int requestedWeaponIndex;
        [Net(8, PacketMetadata.ImportantSortable)] private int switchSequence;
        [Net(9)] private int fireSequence;
        [Net(10)] private bool hasLook;

        public float MoveX => moveX;
        public float MoveZ => moveZ;
        public float Yaw => yaw;
        public float Pitch => pitch;
        public bool IsFireHeld => isFireHeld;
        public int JumpSequence => jumpSequence;
        public int ReloadSequence => reloadSequence;
        public int SwitchSequence => switchSequence;
        public int RequestedWeaponIndex => requestedWeaponIndex;
        public int FireSequence => fireSequence;
        public bool HasLook => hasLook;

        public void SetMove(float moveX, float moveZ)
        {
            this.moveX = moveX;
            this.moveZ = moveZ;
        }

        public void SetLook(float yaw, float pitch)
        {
            this.yaw = yaw;
            this.pitch = pitch;
            hasLook = true;
        }

        public void SetFireHeld(bool isFireHeld)
        {
            this.isFireHeld = isFireHeld;
        }

        public void RequestFire()
        {
            fireSequence++;
        }

        public void RequestJump()
        {
            jumpSequence++;
        }

        public void RequestReload()
        {
            reloadSequence++;
        }

        public void RequestWeapon(int weaponIndex)
        {
            requestedWeaponIndex = weaponIndex;
            switchSequence++;
        }
    }
}
