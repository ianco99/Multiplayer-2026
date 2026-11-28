namespace NetBanana.Replay
{
    public readonly struct ReplayRecord
    {
        private readonly float time;
        private readonly int authorClientID;
        private readonly int packetType;
        private readonly byte[] payload;

        public float Time => time;
        public int AuthorClientID => authorClientID;
        public int PacketType => packetType;
        public byte[] Payload => payload;

        public ReplayRecord(float time, int authorClientID, int packetType, byte[] payload)
        {
            this.time = time;
            this.authorClientID = authorClientID;
            this.packetType = packetType;
            this.payload = payload;
        }
    }
}
