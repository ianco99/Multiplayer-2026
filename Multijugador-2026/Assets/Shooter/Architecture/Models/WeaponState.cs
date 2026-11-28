using NetBanana.Sync;

namespace Shooter.Architecture.Models
{
    public struct WeaponState
    {
        [Net(0)] public int ammo;
        [Net(1)] public int magazine;

        public WeaponState(int ammo, int magazine)
        {
            this.ammo = ammo;
            this.magazine = magazine;
        }
    }
}
