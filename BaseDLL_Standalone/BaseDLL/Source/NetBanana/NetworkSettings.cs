using ianco99.ToolBox.Blueprints;

namespace NetBanana
{
    public sealed class NetworkSettings
    {
        public const string TABLE_NAME = "Network";
        public const string DEFAULT_BLUEPRINT_ID = "Default";

        [BlueprintParameter("Ping Interval")] private float pingInterval = 1f;
        [BlueprintParameter("Client Timeout")] private float clientTimeout = 3f;
        [BlueprintParameter("Server Timeout")] private float serverTimeout = 5f;
        [BlueprintParameter("Sync Tick Rate")] private float syncTickRate = 30f;
        [BlueprintParameter("Simple Refresh Seconds")] private float simpleRefreshSeconds = 1f;
        [BlueprintParameter("Important Give Up Seconds")] private float importantGiveUpSeconds = 10f;
        [BlueprintParameter("Server Connect Retry Seconds")] private float serverConnectRetrySeconds = 30f;
        [BlueprintParameter("Pending Root Seconds")] private float pendingRootSeconds = 10f;
        [BlueprintParameter("Simple RPC Seconds")] private float simpleRPCSeconds = 1f;
        [BlueprintParameter("Minimum Resend Seconds")] private float minimumResendSeconds = 0.1f;
        [BlueprintParameter("Disconnect Grace Seconds")] private float disconnectGraceSeconds = 0.5f;
        [BlueprintParameter("Chat Chunk Bytes")] private int chatChunkBytes = 96;
        [BlueprintParameter("Chat Chunks Per Tick")] private int chatChunksPerTick = 8;
        [BlueprintParameter("Max Chat File Bytes")] private int maxChatFileBytes = 4194304;

        public float PingInterval => pingInterval;
        public float ClientTimeout => clientTimeout;
        public float ServerTimeout => serverTimeout;
        public float SyncTickRate => syncTickRate;
        public float SimpleRefreshSeconds => simpleRefreshSeconds;
        public float ImportantGiveUpSeconds => importantGiveUpSeconds;
        public float ServerConnectRetrySeconds => serverConnectRetrySeconds;
        public float PendingRootSeconds => pendingRootSeconds;
        public float SimpleRPCSeconds => simpleRPCSeconds;
        public float MinimumResendSeconds => minimumResendSeconds;
        public float DisconnectGraceSeconds => disconnectGraceSeconds;
        public int ChatChunkBytes => chatChunkBytes;
        public int ChatChunksPerTick => chatChunksPerTick;
        public int MaxChatFileBytes => maxChatFileBytes;
    }
}
