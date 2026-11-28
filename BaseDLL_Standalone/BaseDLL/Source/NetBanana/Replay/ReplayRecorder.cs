using System;
using System.Collections.Generic;
using ianco99.ToolBox.Services;
using NetBanana.Messages.FundamentalTypes;
using NetBanana.Packets;
using NetBanana.Sync;

namespace NetBanana.Replay
{
    public sealed class ReplayRecorder : IService
    {
        public bool IsPersistance => false;

        private PrimitiveMessageRegistry PrimitiveMessageRegistry => ServiceProvider.Instance.GetService<PrimitiveMessageRegistry>();

        private readonly List<ReplayRecord> records;
        private bool isRecording;
        private float startTime;

        public bool IsRecording => isRecording;
        public int RecordCount => records.Count;

        public ReplayRecorder()
        {
            records = new List<ReplayRecord>();
        }

        public void Begin(float now)
        {
            records.Clear();
            startTime = now;
            isRecording = true;
        }

        public void Stop()
        {
            isRecording = false;
        }

        public void RecordSent(ReplicationMessage message, int authorClientID, float now)
        {
            Record(message, authorClientID, now);
        }

        public void RecordExecuted(ReplicationMessage message, float now)
        {
            Record(message, message.AuthorClientID, now);
        }

        public ReplayFile CreateFile(int authority, int transport, string playerNames, string mapID)
        {
            return new ReplayFile(authority, transport, playerNames, mapID, DateTime.Now.Ticks, new List<ReplayRecord>(records));
        }

        private void Record(ReplicationMessage message, int authorClientID, float now)
        {
            if (!isRecording)
                return;

            byte[] payload = PrimitiveMessageRegistry.Encode(message.Path, message.Value, message.ValueType, out PacketType packetType);
            records.Add(new ReplayRecord(now - startTime, authorClientID, packetType.Value, payload));
        }
    }
}
