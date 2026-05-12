using ianco99.ToolBox.DataFlow;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs.Events;
using UnityEngine;

namespace Gameplay
{
	public class NetworkConsole
	{
		EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>(); 
		
		public NetworkConsole()
		{
		    EventBus.Subscribe<ConsoleLogEvent>((EventBus.EventCallback<ConsoleLogEvent>)UnityLog);
            EventBus.Subscribe<ConsoleWarningEvent>((EventBus.EventCallback<ConsoleWarningEvent>)UnityWarning);
            EventBus.Subscribe<ConsoleErrorEvent>((EventBus.EventCallback<ConsoleErrorEvent>)UnityError);	
		}

		private void UnityLog(in ConsoleLogEvent consoleLogEvent)
		{
			Debug.Log(consoleLogEvent.message);
		}

		private void UnityWarning(in ConsoleWarningEvent consoleWarningEvent)
		{
			Debug.LogWarning(consoleWarningEvent.message);
		}

		private void UnityError(in ConsoleErrorEvent consoleErrorEvent)
		{
			Debug.LogError(consoleErrorEvent.message);
		}
	}
}