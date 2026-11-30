using ianco99.ToolBox.Blueprints;
using NetBanana.Transport;

namespace Matchmaker.Tables
{
    internal struct MatchmakerSettings
    {
        [BlueprintParameter("Server Port Start")] public int serverPortStart;
        [BlueprintParameter("Server Port Count")] public int serverPortCount;
        [BlueprintParameter("Max Match Seconds")] public float maxMatchSeconds;
        [BlueprintParameter("Player Wait Timeout")] public float playerWaitTimeoutSeconds;
        [BlueprintParameter("Reconnect Window")] public float reconnectWindowSeconds;
        [BlueprintParameter("Match End Grace")] public float matchEndGraceSeconds;
        [BlueprintParameter("Map")] public string mapID;
        [BlueprintParameter("Tick Milliseconds")] public int tickMilliseconds;
        [BlueprintParameter("Use Database")] public bool useDatabase;
        [BlueprintParameter("Transport")] public TransportKind transport;
    }
}
