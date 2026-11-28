using System;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs.Events;
using UnityEngine;

namespace Shooter.View.Console
{
    public sealed class UnityConsoleView : IDisposable
    {
        private const string LOG_PREFIX = "[NetBanana] ";

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public UnityConsoleView()
        {
            EventBus.Subscribe<ConsoleLogEvent>(OnConsoleLog);
            EventBus.Subscribe<ConsoleWarningEvent>(OnConsoleWarning);
            EventBus.Subscribe<ConsoleErrorEvent>(OnConsoleError);
        }

        private void OnConsoleLog(in ConsoleLogEvent consoleLogEvent)
        {
            Debug.Log(LOG_PREFIX + consoleLogEvent.message);
        }

        private void OnConsoleWarning(in ConsoleWarningEvent consoleWarningEvent)
        {
            Debug.LogWarning(LOG_PREFIX + consoleWarningEvent.message);
        }

        private void OnConsoleError(in ConsoleErrorEvent consoleErrorEvent)
        {
            Debug.LogError(LOG_PREFIX + consoleErrorEvent.message);
        }

        public void Dispose()
        {
            EventBus.UnSubscribe<ConsoleLogEvent>(OnConsoleLog);
            EventBus.UnSubscribe<ConsoleWarningEvent>(OnConsoleWarning);
            EventBus.UnSubscribe<ConsoleErrorEvent>(OnConsoleError);
        }
    }
}
