using System;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs.Events;
using UnityEngine;

namespace Shooter.View.Console
{
    public sealed class UnityConsoleView : IDisposable
    {
        private const string LOG_FORMAT = "[NetBanana {0:0.00}] {1}";

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public UnityConsoleView()
        {
            EventBus.Subscribe<ConsoleLogEvent>(OnConsoleLog);
            EventBus.Subscribe<ConsoleWarningEvent>(OnConsoleWarning);
            EventBus.Subscribe<ConsoleErrorEvent>(OnConsoleError);
        }

        private void OnConsoleLog(in ConsoleLogEvent consoleLogEvent)
        {
            Debug.Log(string.Format(LOG_FORMAT, Time.realtimeSinceStartup, consoleLogEvent.message));
        }

        private void OnConsoleWarning(in ConsoleWarningEvent consoleWarningEvent)
        {
            Debug.LogWarning(string.Format(LOG_FORMAT, Time.realtimeSinceStartup, consoleWarningEvent.message));
        }

        private void OnConsoleError(in ConsoleErrorEvent consoleErrorEvent)
        {
            Debug.LogError(string.Format(LOG_FORMAT, Time.realtimeSinceStartup, consoleErrorEvent.message));
        }

        public void Dispose()
        {
            EventBus.UnSubscribe<ConsoleLogEvent>(OnConsoleLog);
            EventBus.UnSubscribe<ConsoleWarningEvent>(OnConsoleWarning);
            EventBus.UnSubscribe<ConsoleErrorEvent>(OnConsoleError);
        }
    }
}
