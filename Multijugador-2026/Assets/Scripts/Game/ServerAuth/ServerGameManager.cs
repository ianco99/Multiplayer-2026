using System.Collections;
using System.Collections.Generic;
using Game.Model;
using Game.ServerAuth;
using Game.Simulation;
using Gameplay;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Messages;
using NetBanana.Messages.ArchitecturalTypes;
using NetBanana.Reflection;
using UnityEngine;
using Quaternion = System.Numerics.Quaternion;
using Random = System.Random;
using Vector3 = System.Numerics.Vector3;

public class ServerGameManager : MonoBehaviour
{
	private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
	private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

	[SerializeField] public NetworkPrefabEntry[] instantiableObjects;
	[SerializeField] private Transform castle0;
	[SerializeField] private Transform castle1;
	[SerializeField] private ServerMapManager serverMapManager;
	
	[Net(10000)] public int currentTurn;
	[Net(10001)] public int turnCurrency = 8;
	
	private long seed;

	public Random randomGen;
	
	private void Awake()
	{
		EventBus.Subscribe<ProcessPacketEvent<NetGameStart>>(OnGameStart);

		if (GameSession.bootstrappedSession)
		{
			EventBus.Subscribe<ProcessPacketEvent<NetSpawnApproval>>(HandleSpawnEvent);
			StartCoroutine(WaitForConnections());
		}
	}

	private void OnGameStart(in ProcessPacketEvent<NetGameStart> callback)
	{
		EventBus.Raise<StartRootEvent>(GetType(), this, -1);
	}

	private void HandleSpawnEvent(in ProcessPacketEvent<NetSpawnApproval> callback)
	{
		UnityEngine.Vector3 data = new UnityEngine.Vector3(callback.message.Position.X, callback.message.Position.Y,
			callback.message.Position.Z);

		UnityEngine.Quaternion rotatt = new UnityEngine.Quaternion(callback.message.Rotation.X,
			callback.message.Rotation.Y,
			callback.message.Rotation.Z, callback.message.Rotation.W);
		
		for (int i = 0; i < instantiableObjects.Length; i++)
		{
			if (instantiableObjects[i].typeId == callback.message.TypeId)
			{
				var daata = Instantiate(instantiableObjects[i].prefab, data, rotatt);

				daata.GetComponent<NetworkBehaviour>()
					.Setup(callback.message.OwnerClientId, callback.message.EntityInstanceId);

				if (callback.message.TypeId == 2 || callback.message.TypeId == 3)
				{
					ServerUnitModel unit = daata.GetComponent<ServerUnitModel>();
					unit.SetUpNetwork(serverMapManager,callback.message.OwnerClientId, callback.message.TypeId);

					serverMapManager.PlaceOccupant(unit, serverMapManager.WorldToGrid(data));
				}
				else if (callback.message.TypeId == 0 || callback.message.TypeId == 1)
				{
					ServerCastleModel castle = daata.GetComponent<ServerCastleModel>();
					castle.SetUpNetwork(callback.message.OwnerClientId, callback.message.TypeId);

					serverMapManager.PlaceOccupant(castle, serverMapManager.WorldToGrid(data));
				}
			}
		}
	}

	private IEnumerator WaitForConnections()
	{
		yield return new WaitForSeconds(10.0f);
		NetworkService.SendGameStart();
		
		SetupGame();
	}
	

	public void ChangeTurn()
	{
		currentTurn = currentTurn == 0 ? 1 : 0;
		turnCurrency = GameRules.ActionPointsPerTurn;

		Debug.LogError("Turn changed to " + currentTurn + " with currency " + turnCurrency);
	}

	public void SpawnUnit(int factionId, UnityEngine.Vector3 world)
	{
		SpawnEntity(factionId == 0 ? 2 : 3, -1, GetNumerics(world),
			GetNumerics(UnityEngine.Quaternion.identity));
	}

	private void SetupGame()
	{
		Debug.Log("Setting up game");

		currentTurn = 0;
		turnCurrency = GameRules.ActionPointsPerTurn;

		seed = NetworkService.RandSeed;
		
		randomGen = new Random((int)seed);

		SetUpFaction0();
		SetUpFaction1();
	}
	
	private void SetUpFaction0()
	{
		Debug.Log("Setting up faction 0");
		SpawnEntity(0, -1, GetNumerics(castle0.position),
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
			SpawnEntity(2, -1, new Vector3(unitsToAdd[i].x, castle1.position.y, unitsToAdd[i].y),
				GetNumerics(UnityEngine.Quaternion.identity));
		}
	}
	
	private void SetUpFaction1()
	{
		Debug.Log("Setting up faction 1");

		SpawnEntity(1, -1, GetNumerics(castle1.position),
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
			SpawnEntity(3, -1, new Vector3(unitsToAdd[i].x, castle0.position.y, unitsToAdd[i].y),
				GetNumerics(UnityEngine.Quaternion.identity));
		}
	}
	
	public static Vector3 GetNumerics(UnityEngine.Vector3 v3)
	{
		return new Vector3(v3.x, v3.y, v3.z);
	}

	public static Quaternion GetNumerics(UnityEngine.Quaternion q4)
	{
		return new Quaternion(q4.x, q4.y, q4.z, q4.w);
	}
	
	private void SpawnEntity(int typeId, int ownerId, Vector3 position, Quaternion rotation)
	{
		if (NetworkService.IsServer)
			NetworkService.ServerSpawn(typeId, ownerId, position, rotation);
	}
}