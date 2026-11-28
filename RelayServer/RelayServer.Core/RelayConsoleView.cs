using System;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs.Events;

namespace RelayServer.Core
{
    internal sealed class RelayConsoleView : IDisposable
    {
        private const string WARNING_PREFIX = "[Warning] ";
        private const string ERROR_PREFIX = "[Error] ";
        private const string TIME_FORMAT = "HH:mm:ss";

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private readonly string matchPrefix;

        public RelayConsoleView(int matchID)
        {
            matchPrefix = $"[Relay {matchID}] ";

            EventBus.Subscribe<ConsoleLogEvent>(OnConsoleLog);
            EventBus.Subscribe<ConsoleWarningEvent>(OnConsoleWarning);
            EventBus.Subscribe<ConsoleErrorEvent>(OnConsoleError);
        }

        public void Write(string message)
        {
            Console.WriteLine($"{DateTime.Now.ToString(TIME_FORMAT)} {matchPrefix}{message}");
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
            Console.Error.WriteLine($"{DateTime.Now.ToString(TIME_FORMAT)} {matchPrefix}{ERROR_PREFIX}{consoleErrorEvent.message}");
        }

        public void Dispose()
        {
            EventBus.UnSubscribe<ConsoleLogEvent>(OnConsoleLog);
            EventBus.UnSubscribe<ConsoleWarningEvent>(OnConsoleWarning);
            EventBus.UnSubscribe<ConsoleErrorEvent>(OnConsoleError);
        }
    }
}
