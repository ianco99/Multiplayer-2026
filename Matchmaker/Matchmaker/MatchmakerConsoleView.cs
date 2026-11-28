using System;
using System.Collections.Concurrent;
using System.Threading;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs.Events;

namespace Matchmaker
{
    internal sealed class MatchmakerConsoleView : IDisposable
    {
        private const string WARNING_PREFIX = "[Warning] ";
        private const string ERROR_PREFIX = "[Error] ";
        private const string TIME_FORMAT = "HH:mm:ss";

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private readonly ConcurrentQueue<string> pendingCommands;
        private readonly Thread commandReaderThread;

        public MatchmakerConsoleView()
        {
            pendingCommands = new ConcurrentQueue<string>();

            EventBus.Subscribe<ConsoleLogEvent>(OnConsoleLog);
            EventBus.Subscribe<ConsoleWarningEvent>(OnConsoleWarning);
            EventBus.Subscribe<ConsoleErrorEvent>(OnConsoleError);

            commandReaderThread = new Thread(ReadCommands);
            commandReaderThread.IsBackground = true;
            commandReaderThread.Start();
        }

        public bool TryTakeCommand(out string command)
        {
            return pendingCommands.TryDequeue(out command);
        }

        public void Write(string message)
        {
            Console.WriteLine($"{DateTime.Now.ToString(TIME_FORMAT)} {message}");
        }

        private void OnConsoleLog(in ConsoleLogEvent consoleLogEvent)
        {
            Write(consoleLogEvent.message);
        }

        private void OnConsoleWarning(in ConsoleWarningEvent consoleWarningEvent)
        {
            Write(WARNING_PREFIX + consoleWarningEvent.message);
        }

        private void OnConsoleError(in ConsoleErrorEvent consoleErrorEvent)
        {
            Console.Error.WriteLine($"{DateTime.Now.ToString(TIME_FORMAT)} {ERROR_PREFIX}{consoleErrorEvent.message}");
        }

        private void ReadCommands()
        {
            string line = Console.ReadLine();

            while (line != null)
            {
                if (line.Trim().Length > 0)
                    pendingCommands.Enqueue(line.Trim());

                line = Console.ReadLine();
            }
        }

        public void Dispose()
        {
            EventBus.UnSubscribe<ConsoleLogEvent>(OnConsoleLog);
            EventBus.UnSubscribe<ConsoleWarningEvent>(OnConsoleWarning);
            EventBus.UnSubscribe<ConsoleErrorEvent>(OnConsoleError);
        }
    }
}
