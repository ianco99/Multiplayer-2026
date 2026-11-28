namespace Shooter.Architecture.Client
{
    public static class MenuStates
    {
        public const int IDLE = 0;
        public const int CONNECTING = 1;
        public const int QUEUED = 2;
        public const int BROWSING = 3;
        public const int MATCH_FOUND = 4;
        public const int REJECTED = 5;
        public const int LOST_CONNECTION = 6;
        public const int BROWSING_REPLAYS = 7;
    }
}
