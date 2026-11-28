using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Chat.Events;
using NetBanana.Factory;
using NetBanana.Replay;
using NetBanana.Replay.Events;
using SyncLab.Models;
using SyncLab.Models.Events;

namespace SyncLab.Network
{
    public sealed class LabReplayRunner
    {
        private const float REPLAY_SPEED = 4f;
        private const float SETTLE_SECONDS = 1f;
        private const float TIMEOUT_MARGIN_SECONDS = 5f;
        private const int EXPECTED_COLOR = 5;
        private const string EXPECTED_ANNOUNCEMENT = "color 5";

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
        private ReplayPlayer ReplayPlayer => ServiceProvider.Instance.GetService<ReplayPlayer>();
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private readonly SyncLabArguments arguments;
        private readonly SyncLabReport report;
        private readonly List<string> announcements;
        private readonly List<string> chatMessages;
        private readonly List<LabCubeModel> cubes;
        private bool isFinished;

        public LabReplayRunner(SyncLabArguments arguments, SyncLabReport report)
        {
            this.arguments = arguments;
            this.report = report;
            announcements = new List<string>();
            chatMessages = new List<string>();
            cubes = new List<LabCubeModel>();
        }

        public void Run()
        {
            using (SyncLabNode node = new SyncLabNode("[replay]"))
            {
                EventBus.Subscribe<LabAnnouncedEvent>(OnLabAnnounced);
                EventBus.Subscribe<ChatMessagePublishedEvent>(OnChatMessagePublished);
                EventBus.Subscribe<ReplayFinishedEvent>(OnReplayFinished);

                ReplayFile replayFile = ReplayFile.Read(arguments.ReplayFilePath);
                NetworkService.StartReplay(replayFile);
                ReplayPlayer.SetSpeed(REPLAY_SPEED);

                float elapsed = 0f;
                float timeoutSeconds = replayFile.Duration / REPLAY_SPEED + TIMEOUT_MARGIN_SECONDS;

                while (!isFinished && elapsed < timeoutSeconds)
                {
                    elapsed += node.Step();
                }

                float settleElapsed = 0f;

                while (settleElapsed < SETTLE_SECONDS)
                {
                    settleElapsed += node.Step();
                }

                Check(replayFile);

                EventBus.UnSubscribe<LabAnnouncedEvent>(OnLabAnnounced);
                EventBus.UnSubscribe<ChatMessagePublishedEvent>(OnChatMessagePublished);
                EventBus.UnSubscribe<ReplayFinishedEvent>(OnReplayFinished);
            }
        }

        private void Check(ReplayFile replayFile)
        {
            string suite = arguments.Suite;
            string expectedLabel = $"cube for {replayFile.PlayerNames}";
            report.Check(suite, "replay played to the end", isFinished, $"{replayFile.Records.Count} records");

            NetworkFactory.CollectModels(cubes);
            report.Check(suite, "replayed registry spawned the cube", cubes.Count == 1, $"{cubes.Count} cubes");

            if (cubes.Count != 1)
                return;

            LabCubeModel cube = cubes[0];
            report.Check(suite, "replayed encrypted label", cube.Label == expectedLabel, $"label '{cube.Label}'");
            report.Check(suite, "replayed position moved", cube.PositionX > 0f, $"position {cube.PositionX}");
            report.Check(suite, "replayed color and history (request not executed twice)", cube.Color == EXPECTED_COLOR && cube.History.Count == 1, $"color {cube.Color}, history {cube.History.Count}");
            report.Check(suite, "mirrored RPC replayed exactly once", CountOf(announcements, EXPECTED_ANNOUNCEMENT) == 1, $"{CountOf(announcements, EXPECTED_ANNOUNCEMENT)} announcements");
            report.Check(suite, "chat line replayed exactly once", CountOf(chatMessages, "hello from " + replayFile.PlayerNames) == 1, $"{chatMessages.Count} chat lines");
        }

        private static int CountOf(List<string> lines, string expected)
        {
            int count = 0;

            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i] == expected)
                    count++;
            }

            return count;
        }

        private void OnLabAnnounced(in LabAnnouncedEvent labAnnouncedEvent)
        {
            announcements.Add(labAnnouncedEvent.text);
        }

        private void OnChatMessagePublished(in ChatMessagePublishedEvent chatMessagePublishedEvent)
        {
            chatMessages.Add(chatMessagePublishedEvent.text);
        }

        private void OnReplayFinished(in ReplayFinishedEvent replayFinishedEvent)
        {
            isFinished = true;
        }
    }
}
