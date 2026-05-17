using System;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using UnityEngine;

namespace Gameplay
{
    internal sealed class NetworkStartup : MonoBehaviour
    {
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        ServerManager ServerManager => ServiceProvider.Instance.GetService<ServerManager>();
        private NetworkConsole sdadas;

        [SerializeField] private bool IsServer;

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

            if (IsServer)
                NetworkService.StartServer(port);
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
        }
    }
}
