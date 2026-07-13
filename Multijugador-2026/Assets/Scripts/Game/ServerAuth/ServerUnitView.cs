using System;
using UnityEngine;
using UnityEngine.Events;

namespace Game.ServerAuth
{
	public class ServerUnitView : MonoBehaviour
	{
		public UnityEvent OnOwner0;
		public UnityEvent OnOwner1;

		private ServerUnitModel serverUnit;
		private ServerMapManager serverMap;

		private bool init = false;

		private void Awake()
		{
			serverUnit = GetComponent<ServerUnitModel>();
		}

		private void Update()
		{
			if (init)
				{
				transform.position = serverMap.GridToWorld(new Vector2Int(serverUnit.x, serverUnit.y));
				transform.position = new Vector3(transform.position.x, 3, transform.position.z);
					}
		}

		public void SetUpNetworkView(ServerMapManager mapManager, int faction)
		{
			serverMap = mapManager;
			if (faction == 0)
				OnOwner0.Invoke();
			else
				OnOwner1.Invoke();

			init = true;
		}
	}
}