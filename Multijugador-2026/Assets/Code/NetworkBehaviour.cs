using System;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
using UnityEngine;

namespace NetBanana.Unity
{
	public class NetworkBehaviour : MonoBehaviour
	{
		private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
		
		public virtual void Init(Type behaviourType, object behaviourObject)
		{
		}
	}
}