using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs.Events;

namespace NetBanana.Logs
{
    internal static class NetBananaConsole
    {
        private static EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public static void Log(string message)
        {
            EventBus.Raise<ConsoleLogEvent>(message);
        }

        public static void Warning(string message)
        {
            EventBus.Raise<ConsoleWarningEvent>(message);
        }

        public static void Error(string message)
        {
            EventBus.Raise<ConsoleErrorEvent>(message);
        }
    }
}