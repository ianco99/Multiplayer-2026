using ianco99.ToolBox.Events;

namespace NetBanana.Matchmaking.Events
{
    public struct StoredReplayChunkReceivedEvent : IEvent
    {
        public int replayID;
        public int chunkIndex;
        public int chunkCount;
        public int totalBytes;
        public string base64Chunk;

        public void Assign(params object[] parameters)
        {
            replayID = (int)parameters[0];
            chunkIndex = (int)parameters[1];
            chunkCount = (int)parameters[2];
            totalBytes = (int)parameters[3];
            base64Chunk = parameters[4] as string;
        }

        public void Reset()
        {
            replayID = default(int);
            chunkIndex = default(int);
            chunkCount = default(int);
            totalBytes = default(int);
            base64Chunk = default(string);
        }
    }
}
