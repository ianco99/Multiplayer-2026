namespace Gameplay
{
    public static class NetworkSpawnContext
    {
        private static bool hasPendingOwner;
        private static int pendingOwnerClientId;

        public static void SetPendingOwner(int ownerClientId)
        {
            hasPendingOwner = true;
            pendingOwnerClientId = ownerClientId;
        }

        public static int ConsumePendingOwner(int fallbackOwnerClientId)
        {
            if (!hasPendingOwner)
                return fallbackOwnerClientId;

            hasPendingOwner = false;
            return pendingOwnerClientId;
        }
    }
}
