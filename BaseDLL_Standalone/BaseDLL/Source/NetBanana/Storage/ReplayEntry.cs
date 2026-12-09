namespace NetBanana.Storage
{
    public readonly struct ReplayEntry
    {
        private readonly int replayID;
        private readonly string playerNames;
        private readonly string mapID;
        private readonly int authority;
        private readonly int transport;
        private readonly long dateTicks;
        private readonly int sizeBytes;

        public int ReplayID => replayID;
        public string PlayerNames => playerNames;
        public string MapID => mapID;
        public int Authority => authority;
        public int Transport => transport;
        public long DateTicks => dateTicks;
        public int SizeBytes => sizeBytes;

        public ReplayEntry(int replayID, string playerNames, string mapID, int authority, int transport, long dateTicks, int sizeBytes)
        {
            this.replayID = replayID;
            this.playerNames = playerNames;
            this.mapID = mapID;
            this.authority = authority;
            this.transport = transport;
            this.dateTicks = dateTicks;
            this.sizeBytes = sizeBytes;
        }
    }
}
