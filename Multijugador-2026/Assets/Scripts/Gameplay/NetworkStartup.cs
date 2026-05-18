using System.Net;
using BaseDLL.Source.BaseDLL.Events;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using Network.Messages;
using Network.Packets;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gameplay
{
    internal sealed class NetworkStartup : MonoBehaviour
    {
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkConsole sdadas;

        [SerializeField] private bool IsServer;

        private const string TrackSceneName = "Track0";

        private void Start()
        {
            ServiceProvider.Instance.AddService<NetworkService>(new NetworkService());
            NetworkService.Init();
            NetworkService.LateInit();
            sdadas = new NetworkConsole();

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

            EventBus.Subscribe<ProcessPacketEvent<NetServerRedirect>>(OnServerRedirect);

            if (GameSession.RedirectAddress != null)
            {
                IPAddress addr = GameSession.RedirectAddress;
                int redirectPort = GameSession.RedirectPort;
                GameSession.RedirectAddress = null;
                NetworkService.StartClient(addr, redirectPort, GameSession.PlayerName);
            }
            else if (IsServer)
            {
                NetworkService.StartServer(port);
            }
        }

        private void OnServerRedirect(in ProcessPacketEvent<NetServerRedirect> e)
        {
            GameSession.RedirectAddress = new IPAddress(e.message.address);
            GameSession.RedirectPort = e.message.port;
            SceneManager.LoadScene(TrackSceneName);
        }

        private void Update()
        {
            NetworkService.Tick(Time.deltaTime);

            if (Input.GetKeyDown(KeyCode.G))
                NetworkService.SimplePacket();
            if (Input.GetKeyDown(KeyCode.H))
                NetworkService.SortablePacket();
            if (Input.GetKeyDown(KeyCode.V))
                NetworkService.ImportantPacket();
            if (Input.GetKeyDown(KeyCode.B))
                NetworkService.ImportantSortablePacket();
            if (Input.GetKeyDown(KeyCode.N))
                NetworkService.CriticalPacket();
            if (Input.GetKeyDown(KeyCode.M))
                NetworkService.CriticalEncryptedPacket();
        }

        private void OnDestroy()
        {
            NetworkService.Dispose();
            ServiceProvider.Instance.ClearAllServices();
        }
    }
}
