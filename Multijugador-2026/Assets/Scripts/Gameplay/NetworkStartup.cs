using System.Collections;
using BaseDLL.Source.BaseDLL.Events;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Network.BaseDLL;
using Network.Messages;
using Network.Packets;
using System.Net;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gameplay
{
    internal sealed class NetworkStartup : MonoBehaviour
    {
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkConsole _console;

        [SerializeField] private bool IsServer;
        [SerializeField] private bool IsGameServer;

        private const string TrackSceneName = "Track0";

        private void Start()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int port = 5005;
            int trackId = 0;

            if (args.Length >= 3
                && int.TryParse(args[1], out int parsedPort)
                && int.TryParse(args[2], out int parsedTrack))
            {
                port = parsedPort;
                trackId = parsedTrack;
                IsServer = true;
            }

            GameSession.TrackId = trackId;

            SetupNetworkServices();

            if (IsServer)
            {
                NetworkService.StartServer(port);
                return;
            }

            if (IsGameServer)
            {
                StartCoroutine(DAtita());
            }
        }

        private IEnumerator DAtita()
        {
            yield return new WaitForSeconds(5.0f);
NetBananaConsole.Error($"SENDING HANDSHAKE WITH INFORMATION: {GameSession.RedirectAddress} , {GameSession.RedirectPort} , {GameSession.PlayerName}");
                NetworkService.StartClientOnGameServer(GameSession.RedirectAddress, GameSession.RedirectPort, GameSession.PlayerName);
        }

        private void SetupNetworkServices()
        {
            ServiceProvider.Instance.AddService<NetworkService>(new NetworkService());
            NetworkService.Init();
            NetworkService.LateInit();
            _console = new NetworkConsole();
            EventBus.Subscribe<ProcessPacketEvent<NetServerRedirect>>(OnServerRedirect);
            EventBus.Subscribe<ProcessPacketEvent<NetGameplayTest>>(OnGameplayTest);
        }

        private void OnServerRedirect(in ProcessPacketEvent<NetServerRedirect> e)
        {
            GameSession.RedirectAddress = new IPAddress(e.message.address);
            GameSession.RedirectPort = e.message.port;
            SceneManager.LoadScene(TrackSceneName);
        }

        private void OnGameplayTest(in ProcessPacketEvent<NetGameplayTest> e)
        {
            int realSenderId = e.packet.clientId;
            PacketMetadata tier = e.packet.packetMetadata;
            string text = e.message.text;

            if (NetworkService.IsServer)
            {
                NetworkService.RelayGameplayTest(tier, realSenderId, text);
                NetBananaConsole.Error($"RELAY [{tier}] from clientId={realSenderId}: \"{text}\"");
                return;
            }

            NetBananaConsole.Error($"GAMEPLAY TEST RECEIVED [{tier}] from clientId={e.message.senderClientId}: \"{text}\"");
        }

        private void Update()
        {
            NetworkService.Tick(Time.deltaTime);

            if (Input.GetKeyDown(KeyCode.G)) { Debug.LogError("[KEY G] Sending Simple"); NetworkService.SimplePacket(); }
            if (Input.GetKeyDown(KeyCode.H)) { Debug.LogError("[KEY H] Sending Sortable"); NetworkService.SortablePacket(); }
            if (Input.GetKeyDown(KeyCode.V)) { Debug.LogError("[KEY V] Sending Important"); NetworkService.ImportantPacket(); }
            if (Input.GetKeyDown(KeyCode.B)) { Debug.LogError("[KEY B] Sending ImportantSortable"); NetworkService.ImportantSortablePacket(); }
            if (Input.GetKeyDown(KeyCode.N)) { Debug.LogError("[KEY N] Sending Critical"); NetworkService.CriticalPacket(); }
            if (Input.GetKeyDown(KeyCode.M)) { Debug.LogError("[KEY M] Sending CriticalEncrypted"); NetworkService.CriticalEncryptedPacket(); }
        }

        private void OnDestroy()
        {
            NetworkService.Dispose();
            ServiceProvider.Instance.ClearAllServices();
        }
    }
}
