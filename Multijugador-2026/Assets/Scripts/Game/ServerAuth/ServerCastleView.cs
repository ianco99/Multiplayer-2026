using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace Game.ServerAuth
{
	public class ServerCastleView : MonoBehaviour
	{
		public UnityEvent OnOwner0;
		public UnityEvent OnOwner1;

		[SerializeField] private TextMeshProUGUI healthText;

		private ServerCastleModel serverCastle;

		private void Awake()
		{
			serverCastle = GetComponent<ServerCastleModel>();
		}

		private void Update()
		{
			if (healthText != null)
				healthText.text = serverCastle.hp.ToString();
		}

		public void SetUpNetworkView(int faction)
		{
			if(faction == 0)
				OnOwner0.Invoke();
			else
				OnOwner1.Invoke();
		}
	}
}
