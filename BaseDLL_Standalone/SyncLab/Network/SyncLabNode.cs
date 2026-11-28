using System;
using System.Diagnostics;
using System.Threading;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Factory;
using NetBanana.Logs.Events;
using NetBanana.Matchmaking;

namespace SyncLab.Network
{
    public sealed class SyncLabNode : IDisposable
    {
        private const int FRAME_MILLISECONDS = 10;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
        private MatchmakerClient MatchmakerClient => ServiceProvider.Instance.GetService<MatchmakerClient>();

        private readonly Stopwatch stopwatch;
        private readonly string logPrefix;
        private double lastTime;

        public SyncLabNode(string logPrefix)
        {
            this.logPrefix = logPrefix;
            stopwatch = new Stopwatch();

            ServiceProvider.Instance.AddService<EventBus>(new EventBus());
            ServiceProvider.Instance.AddService<TaskerScheduler>(new TaskerScheduler());
            ServiceProvider.Instance.AddService<NetworkService>(new NetworkService(new NetworkSettings()));
            ServiceProvider.Instance.AddService<MatchmakerClient>(new MatchmakerClient());

            EventBus.Subscribe<ConsoleLogEvent>(OnConsoleLog);
            EventBus.Subscribe<ConsoleWarningEvent>(OnConsoleWarning);
            EventBus.Subscribe<ConsoleErrorEvent>(OnConsoleError);

            NetworkService.Init();
            NetworkFactory.RegisterAssembly(typeof(SyncLabNode).Assembly);
            NetworkService.LateInit();
            stopwatch.Start();
        }

        public float Step()
        {
            Thread.Sleep(FRAME_MILLISECONDS);
            double currentTime = stopwatch.Elapsed.TotalSeconds;
            float deltaTime = (float)(currentTime - lastTime);
            lastTime = currentTime;

            NetworkService.PullNetwork();
            EventBus.Tick(deltaTime);
            NetworkService.PushNetwork(deltaTime);
            return deltaTime;
        }

        public void Dispose()
        {
            NetworkService.Dispose();
            MatchmakerClient.Dispose();
            EventBus.UnSubscribe<ConsoleLogEvent>(OnConsoleLog);
            EventBus.UnSubscribe<ConsoleWarningEvent>(OnConsoleWarning);
            EventBus.UnSubscribe<ConsoleErrorEvent>(OnConsoleError);
            ServiceProvider.Instance.ClearAllNonPersistanceServices();
        }

        private void OnConsoleLog(in ConsoleLogEvent consoleLogEvent)
        {
            Console.WriteLine($"{logPrefix} LOG  {consoleLogEvent.message}");
        }

        private void OnConsoleWarning(in ConsoleWarningEvent consoleWarningEvent)
        {
            Console.WriteLine($"{logPrefix} WARN {consoleWarningEvent.message}");
        }

        private void OnConsoleError(in ConsoleErrorEvent consoleErrorEvent)
        {
            Console.WriteLine($"{logPrefix} ERR  {consoleErrorEvent.message}");
        }
    }
}
