namespace NetBanana.Transport
{
    internal readonly struct TransportEvent
    {
        private readonly TransportEventKind kind;
        private readonly int connectionID;
        private readonly byte[] data;

        public TransportEventKind Kind => kind;
        public int ConnectionID => connectionID;
        public byte[] Data => data;

        public TransportEvent(TransportEventKind kind, int connectionID, byte[] data)
        {
            this.kind = kind;
            this.connectionID = connectionID;
            this.data = data;
        }
    }
}
