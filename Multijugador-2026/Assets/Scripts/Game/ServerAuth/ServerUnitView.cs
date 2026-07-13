using UnityEngine;
using UnityEngine.Events;

namespace Game.ServerAuth
{
	public class ServerUnitView : MonoBehaviour
	{
		public UnityEvent OnOwner0;
		public UnityEvent OnOwner1;
		
		public void SetUpNetworkView(int faction)
		{
			if(faction == 0)
				OnOwner0.Invoke();
			else
				OnOwner1.Invoke();
		}
	}
}