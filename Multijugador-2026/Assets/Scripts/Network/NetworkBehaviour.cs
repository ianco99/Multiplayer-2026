using UnityEngine;
using UnityEngine.Events;

namespace Gameplay
{
	public class NetworkBehaviour : MonoBehaviour
	{
		private int ownerId;
		private uint instanceId;

		[SerializeField] private UnityEvent setup0;
		[SerializeField] private UnityEvent setup1;

		public void Setup(int ownerId, uint instanceId)
		{
			this.ownerId = ownerId;
			this.instanceId = instanceId;
			
			if(ownerId == 0)
				setup0.Invoke();
			else
				setup1.Invoke();
				
		}
	}
}