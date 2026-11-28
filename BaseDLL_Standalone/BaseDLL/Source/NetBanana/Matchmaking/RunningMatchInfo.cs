using NetBanana.Sync;

namespace NetBanana.Matchmaking
{
    public struct RunningMatchInfo
    {
        [Net(0)] public int matchID;
        [Net(1)] public int authority;
        [Net(2)] public int transport;
        [Net(3)] public string playerNames;
        [Net(4)] public string mapID;
        [Net(5)] public int runningSeconds;

        public RunningMatchInfo(int matchID, int authority, int transport, string playerNames, string mapID, int runningSeconds)
        {
            this.matchID = matchID;
            this.authority = authority;
            this.transport = transport;
            this.playerNames = playerNames;
            this.mapID = mapID;
            this.runningSeconds = runningSeconds;
        }
    }
}
