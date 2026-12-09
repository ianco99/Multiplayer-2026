namespace NetBanana.Session
{
    public static class SessionEndReasons
    {
        public const int NONE = 0;
        public const int OPPONENT_TIMED_OUT = 1;
        public const int OPPONENT_LEFT = 2;
        public const int RECONNECT_EXPIRED = 3;
        public const int OPPONENT_BANNED = 4;
        public const int FIRST_GAME_REASON = 100;
    }
}
