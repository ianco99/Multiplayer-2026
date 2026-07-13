using System;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using UnityEngine;

namespace Game
{
	public class ServerTurnManager : MonoBehaviour
	{
		NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

		[SerializeField] private ServerGameManager serverGameManager;
		[SerializeField] private GameObject[] uiObjects;

		private void Awake()
		{
		}

		private void Update()
		{
			UpdateTurn(serverGameManager.currentTurn);
		}

		private void OnTurnChangeHandle()
		{
		}

		private void UpdateTurn(int turn)
		{
			ToggleObjects(NetworkService.MyClientId == turn);
		}

		private void ToggleObjects(bool b)
		{
			for (int i = 0; i < uiObjects.Length; i++)
			{
				uiObjects[i].SetActive(b);
			}
		}
	}
}