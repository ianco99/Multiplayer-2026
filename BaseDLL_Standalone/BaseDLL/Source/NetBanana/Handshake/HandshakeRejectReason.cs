namespace NetBanana.Handshake
{
    public enum HandshakeRejectReason
    {
        None = 0,
        NameTaken = 1,
        Banned = 2,
        NotExpected = 3,
        MatchFull = 4,
        VersionMismatch = 5,
        ReconnectExpired = 6,
        InvalidRequest = 7,
    }
}
