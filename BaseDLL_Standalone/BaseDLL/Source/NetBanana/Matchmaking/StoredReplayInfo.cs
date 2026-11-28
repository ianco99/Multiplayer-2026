using NetBanana.Sync;

namespace NetBanana.Matchmaking
{
    public struct StoredReplayInfo
    {
        [Net(0)] public int replayID;
        [Net(1)] public string playerNames;
        [Net(2)] public string mapID;
        [Net(3)] public int authority;
        [Net(4)] public int transport;
        [Net(5)] public string dateText;
        [Net(6)] public int sizeBytes;

        public StoredReplayInfo(int replayID, string playerNames, string mapID, int authority, int transport, string dateText, int sizeBytes)
        {
            this.replayID = replayID;
            this.playerNames = playerNames;
            this.mapID = mapID;
            this.authority = authority;
            this.transport = transport;
            this.dateText = dateText;
            this.sizeBytes = sizeBytes;
        }
    }
}
