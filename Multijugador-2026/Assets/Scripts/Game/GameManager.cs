using System;
using System.Collections;
using System.Collections.Generic;
using Game;
using Game.Model;
using Gameplay;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Messages;
using NetBanana.Messages.ArchitecturalTypes;
using NetBanana.Reflection;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using EventBus = ianco99.ToolBox.Events.EventBus;
using Quaternion = System.Numerics.Quaternion;
using Random = System.Random;
using Vector3 = System.Numerics.Vector3;

public class GameManager : MonoBehaviour
{
	EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
	NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

	[SerializeField] private TextMeshProUGUI myClientText;
	[SerializeField] private TextMeshProUGUI currentTurnText;
	[SerializeField] private TextMeshProUGUI turnCurrencyText0;
	[SerializeField] private TextMeshProUGUI turnCurrencyText1;
	[SerializeField] private NetworkPrefabEntry[] instantiableObjects;
	[SerializeField] private MapManager mapManager;
	[SerializeField] private InputManager inputManager0;
	[SerializeField] private InputManager inputManager1;
	[SerializeField] private Transform castle0;
	[SerializeField] private Transform castle1;

	public Random randomGen;
	[Net(10)] public int currentTurn = -1;
	[Net(20)] public bool changeTurnFlag = false;

	public Action OnTurnChange;

	private long seed;

	private void Awake()
	{
		EventBus.Subscribe<ProcessPacketEvent<NetGameStart>>(SetUpGame);
		EventBus.Subscribe<ProcessPacketEvent<NetSpawnApproval>>(OnSpawnApproval);

		Debug.LogError("1: Server");
		StartCoroutine(WaitForReconnect());
	}

	private IEnumerator WaitForReconnect()
	{
		Debug.LogError("2: Server entered");
		yield return new WaitForSeconds(8.0f);

		Debug.LogError("3: Server entered");
		if (NetworkService.IsServer)
		{
			Debug.LogError("4: Server entered");

			NetworkService.SendGameStart();
		}
	}

	private void OnSpawnApproval(in ProcessPacketEvent<NetSpawnApproval> callback)
	{
		UnityEngine.Vector3 data = new UnityEngine.Vector3(callback.message.Position.X, callback.message.Position.Y,
			callback.message.Position.Z);

		UnityEngine.Quaternion rotatt = new UnityEngine.Quaternion(callback.message.Rotation.X,
			callback.message.Rotation.Y,
			callback.message.Rotation.Z, callback.message.Rotation.W);


		//add network entity component to send the entity ID
		for (int i = 0; i < instantiableObjects.Length; i++)
		{
			if (instantiableObjects[i].typeId == callback.message.TypeId)
			{
				var daata = Instantiate(instantiableObjects[i].prefab, data, rotatt);

				daata.GetComponent<NetworkBehaviour>()
					.Setup(callback.message.OwnerClientId, callback.message.EntityInstanceId);

				if (callback.message.TypeId == 1)
				{
					UnitModel unit = daata.GetComponent<UnitModel>();
					unit.SetUpNetwork(callback.message.OwnerClientId);

					mapManager.PlaceOccupant(unit, mapManager.WorldToGrid(data));
				}
				else if (callback.message.TypeId == 0)
				{
					CastleModel castle = daata.GetComponent<CastleModel>();
					castle.SetUpNetwork(callback.message.OwnerClientId);

					mapManager.PlaceOccupant(castle, mapManager.WorldToGrid(data));
				}
			}
		}
	}

	private void SetUpGame(in ProcessPacketEvent<NetGameStart> callback)
	{
		EventBus.Raise<StartRootEvent>(GetType(), this, -1);

		currentTurn = 0;
		changeTurnFlag = true;
		OnTurnChange?.Invoke();

		seed = NetworkService.RandSeed;

		randomGen = new Random((int)seed);

		if (NetworkService.AuthorityMode == NetworkAuthorityMode.ClientAuthoritative)
		{
			if (NetworkService.MyClientId == 0)
			{
				SetUpFaction0();
			}
			else
			{
				SetUpFaction1();
			}

			inputManager0.SetUpNetwork(0);
			inputManager1.SetUpNetwork(1);
		}
		//Server auth
		else
		{
			if (NetworkService.IsServer)
			{
				SetUpFaction0();
				SetUpFaction1();
			}

			inputManager0.SetUpNetwork(-1);
			inputManager1.SetUpNetwork(-1);
		}
	}

	private void SetUpFaction0()
	{
		NetworkService.SpawnRequestPacket(0, GetNumerics(castle0.position),
			GetNumerics(UnityEngine.Quaternion.identity));

		List<Vector2Int> unitsToAdd = new List<Vector2Int>();
		Vector2Int newPos;
		for (int i = 0; i < 8; i++)
		{
			newPos = new Vector2Int(randomGen.Next(-15, 5), randomGen.Next(5, 15));

			if (!unitsToAdd.Contains(newPos))
			{
				unitsToAdd.Add(newPos);
			}
			else
			{
				i--;
			}
		}

		for (int i = 0; i < 7; i++)
		{
			newPos = new Vector2Int(randomGen.Next(-15, 5), randomGen.Next(5, 15));

			if (!unitsToAdd.Contains(newPos))
			{
				unitsToAdd.Add(newPos);
			}
			else
			{
				i--;
			}
		}

		for (int i = 0; i < unitsToAdd.Count; i++)
		{
			NetworkService.SpawnRequestPacket(1, new Vector3(unitsToAdd[i].x, castle1.position.y, unitsToAdd[i].y),
				GetNumerics(UnityEngine.Quaternion.identity));
		}
	}

	private void SetUpFaction1()
	{
		NetworkService.SpawnRequestPacket(0, GetNumerics(castle1.position),
			GetNumerics(UnityEngine.Quaternion.identity));

		List<Vector2Int> unitsToAdd = new List<Vector2Int>();
		Vector2Int newPos;
		for (int i = 0; i < 8; i++)
		{
			newPos = new Vector2Int(randomGen.Next(5, 15), randomGen.Next(-15, -5));

			if (!unitsToAdd.Contains(newPos))
			{
				unitsToAdd.Add(newPos);
			}
			else
			{
				i--;
			}
		}

		for (int i = 0; i < 7; i++)
		{
			newPos = new Vector2Int(randomGen.Next(5, 15), randomGen.Next(-15, -5));

			if (!unitsToAdd.Contains(newPos))
			{
				unitsToAdd.Add(newPos);
			}
			else
			{
				i--;
			}
		}

		for (int i = 0; i < unitsToAdd.Count; i++)
		{
			NetworkService.SpawnRequestPacket(1, new Vector3(unitsToAdd[i].x, castle0.position.y, unitsToAdd[i].y),
				GetNumerics(UnityEngine.Quaternion.identity));
		}
	}

	private InputManager ActivePlayerInput => currentTurn == 0 ? inputManager0 : inputManager1;

	private void Update()
	{
		myClientText.text = $"My Client: {NetworkService.MyClientId}";
		currentTurnText.text = $"Current turn: {currentTurn}";
		turnCurrencyText0.text = $"TC F0: {inputManager0.currentTurnCurrency}";
		turnCurrencyText1.text = $"TC F1: {inputManager1.currentTurnCurrency}";

		if (changeTurnFlag)
		{
			if (ActivePlayerInput.currentTurnCurrency == 8)
				changeTurnFlag = false;
		}
		else if (ActivePlayerInput.currentTurnCurrency <= 0)
		{
			ChangeTurn();
		}
	}

	public void ChangeTurn()
	{
		currentTurn = currentTurn == 0 ? 1 : 0;
		changeTurnFlag = true;
		OnTurnChange?.Invoke();
	}


	public static Vector3 GetNumerics(UnityEngine.Vector3 v3)
	{
		return new Vector3(v3.x, v3.y, v3.z);
	}

	public static Quaternion GetNumerics(UnityEngine.Quaternion q4)
	{
		return new Quaternion(q4.x, q4.y, q4.z, q4.w);
	}
}