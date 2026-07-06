using System.Collections;
using System.Net;
using BaseDLL.Source.BaseDLL.Entity.Events;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Logs;
using NetBanana.Messages;
using NetBanana.Packets;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gameplay
{
	internal sealed class NetworkStartup : MonoBehaviour
	{
		NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
		EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
		private NetworkConsole _console;

		[SerializeField] private bool IsGameServer;
		[SerializeField] private NetworkAuthorityMode buildAuthorityMode = NetworkAuthorityMode.ClientAuthoritative;
		[SerializeField] private GameObject itemBoxPrefab;
		[SerializeField] private GameObject bananaPrefab;
		[SerializeField] private GameObject oilPatchPrefab;
		[SerializeField] private GameObject bulletPrefab;
		[SerializeField] private Transform[] itemBoxSpawns;

		private bool _spawned = false;

		public NetworkAuthorityMode BuildAuthorityMode => buildAuthorityMode;

		private void Awake()
		{
			DontDestroyOnLoad(gameObject);

			if (IsGameServer)
			{
				StartAuthoritativeServer();
				return;
			}

			SetupNetworkServices();
		}

		private void StartAuthoritativeServer()
		{
			ServiceProvider.Instance.AddService<NetworkService>(new NetworkService());
			NetworkService.Init();
			NetworkService.LateInit();
			_console = new NetworkConsole();

			int port = ParseServerPort();
			NetworkService.StartServer(port, NetworkAuthorityMode.ServerAuthoritative);

			NetBananaConsole.Error($"Authoritative server listening on port {port}");
		}

		private static int ParseServerPort()
		{
			string[] args = System.Environment.GetCommandLineArgs();

			if (args.Length > 1 && int.TryParse(args[1], out int parsedPort))
				return parsedPort;

			return 5005;
		}

		private IEnumerator StartConnectionFlow(float waitTime)
		{
			yield return new WaitForSeconds(waitTime);
			EventBus.Subscribe<ProcessPacketEvent<NetHandshakeAcknowledge>>(OnGameServerHandshakeAck);

			NetBananaConsole.Error(
				$"SENDING HANDSHAKE WITH INFORMATION: {GameSession.RedirectAddress} , {GameSession.RedirectPort} , {GameSession.PlayerName}");
			NetworkService.StartClientOnGameServer(GameSession.RedirectAddress, GameSession.RedirectPort,
				GameSession.PlayerName, buildAuthorityMode);
		}

		private void OnGameServerHandshakeAck(in ProcessPacketEvent<NetHandshakeAcknowledge> context)
		{
			if (_spawned) return;
			_spawned = true;
		}

		private void SetupNetworkServices()
		{
			ServiceProvider.Instance.AddService<NetworkService>(new NetworkService());
			NetworkService.Init();
			NetworkService.LateInit();
			_console = new NetworkConsole();
			EventBus.Subscribe<ProcessPacketEvent<NetServerRedirect>>(OnServerRedirect);
			EventBus.Subscribe<ProcessPacketEvent<NetGameplayTest>>(OnGameplayTest);
			EventBus.Subscribe<ProcessPacketEvent<NetHandshakeAcknowledge>>(OnHandshakeAcknowledged);
			EventBus.Subscribe<DebugRootEvent>(DebugRootHandle);
		}

		private void DebugRootHandle(in DebugRootEvent context)
		{
			context.node.ToString();
		}

		private void OnHandshakeAcknowledged(in ProcessPacketEvent<NetHandshakeAcknowledge> e)
		{
			if (GameSession.bootstrappedSession == false)
				NetworkService.SendMatchRequest(GameSession.PlayerName, GameSession.TrackId);
		}


		private void OnServerRedirect(in ProcessPacketEvent<NetServerRedirect> e)
		{
			NetBananaConsole.Error("Redirecting!");
			GameSession.RedirectAddress = new IPAddress(e.message.address);
			GameSession.RedirectPort = e.message.port;
			SceneManager.LoadScene("GameScene");
			StartCoroutine(StartConnectionFlow(5.0f));
		}

		private void OnGameplayTest(in ProcessPacketEvent<NetGameplayTest> e)
		{
			int realSenderId = e.packet.clientId;
			PacketMetadata tier = e.packet.packetMetadata;
			string text = e.message.text;

			NetBananaConsole.Error(
				$"GAMEPLAY TEST RECEIVED [{tier}] from clientId={e.message.senderClientId}: \"{text}\"");
		}

		private void Update()
		{
			NetworkService.Tick(Time.deltaTime);

			if (Input.GetKeyDown(KeyCode.G))
			{
				Debug.LogError("[KEY G] Sending Spawn Request");

				NetworkService.SpawnRequestPacket(0, System.Numerics.Vector3.One * 5, System.Numerics.Quaternion.Identity);
			}

			if (Input.GetKeyDown(KeyCode.H))
			{
				Debug.LogError("[KEY H] Sending Sortable");
				NetworkService.SortablePacket();
			}

			if (Input.GetKeyDown(KeyCode.V))
			{
				Debug.LogError("[KEY V] Sending Important");
				NetworkService.ImportantPacket();
			}

			if (Input.GetKeyDown(KeyCode.B))
			{
				Debug.LogError("[KEY B] Sending ImportantSortable");
				NetworkService.ImportantSortablePacket();
			}

			if (Input.GetKeyDown(KeyCode.N))
			{
				Debug.LogError("[KEY N] Sending Critical");
				NetworkService.CriticalPacket();
			}

			if (Input.GetKeyDown(KeyCode.M))
			{
				Debug.LogError("[KEY M] Sending CriticalEncrypted");
				NetworkService.CriticalEncryptedPacket();
			}

			if (Input.GetKeyDown(KeyCode.L))
			{
				NetworkConsole.VerboseLogging = !NetworkConsole.VerboseLogging;
				Debug.Log("[KEY L] Verbose network logging: " + NetworkConsole.VerboseLogging);
			}
		}

		private void OnDestroy()
		{
			NetworkService.Dispose();
			ServiceProvider.Instance.ClearAllServices();
		}

		public void ServerConnectionBootstrapper()
		{
			NetBananaConsole.Error("Redirecting!");
			SceneManager.LoadScene("GameScene");
			StartCoroutine(StartConnectionFlow(0.0f));
		}
	}
}