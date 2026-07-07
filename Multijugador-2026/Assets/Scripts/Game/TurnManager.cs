using System;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using UnityEngine;

namespace Game
{
	public class TurnManager : MonoBehaviour
	{
		NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

		[SerializeField] private GameManager gameManager;
		[SerializeField] private GameObject[] uiObjects;

		private void Awake()
		{
			gameManager.OnTurnChange += OnTurnChangeHandle;
		}

		private void OnTurnChangeHandle()
		{
			UpdateTurn(gameManager.currentTurn);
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