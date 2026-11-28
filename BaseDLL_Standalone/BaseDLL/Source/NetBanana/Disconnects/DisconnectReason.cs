namespace NetBanana.Disconnects
{
    public enum DisconnectReason
    {
        Quit = 0,
        Banned = 1,
        MatchEnded = 2,
        ServerShutdown = 3,
        Rejected = 4,
        TimedOut = 5,
        ConnectionLost = 6,
        TransportClosed = 7,
    }
}
