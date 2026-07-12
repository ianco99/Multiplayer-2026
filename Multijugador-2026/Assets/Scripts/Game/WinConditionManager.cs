using System;
using Game.Model;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using UnityEngine;

namespace Game
{
	public class WinConditionManager : MonoBehaviour
	{
		[SerializeField] private GameObject winSign;
		[SerializeField] private GameObject loseSign;
		private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
		private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

		private void Awake()
		{
			EventBus.Subscribe<CastleDestroyedEvent>(OnCastleDestroyed);
		}

		private void OnCastleDestroyed(in CastleDestroyedEvent callback)
		{
			//Lost
			if (callback.ownerClientId == NetworkService.MyClientId)
			{
				loseSign.SetActive(true);
				winSign.SetActive(false);
			}
			else
			{
				winSign.SetActive(true);
				loseSign.SetActive(false);
			}
		}
	}
}