using System;
using System.Collections;
using System.Collections.Generic;
using BaseDLL.Source.BaseDLL.Events;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using System.Net;
using UnityEngine;
using UnityEngine.SceneManagement;
using NetBanana.BaseDLL;
using NetBanana.Messages;
using NetBanana;
using NetBanana.Packets;

namespace Gameplay
{
    internal sealed class NetworkStartup : MonoBehaviour
    {
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkConsole _console;

        [SerializeField] private bool IsGameServer;
        [SerializeField] private GameObject[] carPrefabs;
        [SerializeField] private GameObject itemBoxPrefab;
        [SerializeField] private GameObject bananaPrefab;
        [SerializeField] private GameObject oilPatchPrefab;
        [SerializeField] private GameObject bulletPrefab;
        [SerializeField] private Transform[] itemBoxSpawns;

        private bool _spawned = false;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);

            SetupNetworkServices();
            RegisterGameplayTypes();


            if (IsGameServer)
            {
                EventBus.Subscribe<ProcessPacketEvent<NetHandshakeAcknowledge>>(OnGameServerHandshakeAck);
                StartCoroutine(StartConnectionFlow());
                BroadcastRaceStart();
            }
        }


        private void BroadcastRaceStart()
        {
            List<KeyValuePair<int, Client>> connections = new List<KeyValuePair<int, Client>>(NetworkService.Connections);
            NetBananaConsole.Error($"[NetworkStartup] Broadcasting race start to {connections.Count} connections");
            for (int i = 0; i < connections.Count; i++)
            {
                if (connections[i].Value.ipEndPoint == null) continue;
                NetworkPacket packet = NetworkService.CustomPacket(
                    new PacketType(0),
                    PacketMetadata.Critical,
                    connections[i].Key,
                    Array.Empty<byte>());
                NetworkService.SendToConnection(packet, connections[i].Value.ipEndPoint);
            }
        }

        private void HandshakeAckReceived(in ProcessPacketEvent<NetHandshakeAcknowledge> context)
        {
            if (IsGameServer)
                RegisterGameplayTypes();
        }


        private IEnumerator StartConnectionFlow()
        {
            yield return new WaitForSeconds(5.0f);
            NetBananaConsole.Error($"SENDING HANDSHAKE WITH INFORMATION: {GameSession.RedirectAddress} , {GameSession.RedirectPort} , {GameSession.PlayerName}");
            NetworkService.StartClientOnGameServer(GameSession.RedirectAddress, GameSession.RedirectPort, GameSession.PlayerName);
            RegisterGameplayTypes();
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
            EventBus.Subscribe<ProcessPacketEvent<NetSpawnApproval>>(OnLoggii);
            EventBus.Subscribe<ProcessPacketEvent<NetServerRedirect>>(OnServerRedirect);
            EventBus.Subscribe<ProcessPacketEvent<NetGameplayTest>>(OnGameplayTest);
            EventBus.Subscribe<ProcessPacketEvent<NetHandshakeAcknowledge>>(OnHandshakeAcknowledged);
        }

        private void OnLoggii(in ProcessPacketEvent<NetSpawnApproval> callback)
        {
            Debug.LogError("SEXO POR EL ORTO");
        }

        private void RegisterGameplayTypes()
        {
        }

        private void OnHandshakeAcknowledged(in ProcessPacketEvent<NetHandshakeAcknowledge> e)
        {
            NetworkService.SendMatchRequest(GameSession.PlayerName, GameSession.TrackId);
        }

        private void OnServerRedirect(in ProcessPacketEvent<NetServerRedirect> e)
        {
            NetBananaConsole.Error("Redirecting!");
            GameSession.RedirectAddress = new IPAddress(e.message.address);
            GameSession.RedirectPort = e.message.port;
            string sceneName = GameSession.TrackId == 0 ? "Track0" : "Track1";
            SceneManager.LoadScene(sceneName);
        }

        private void OnGameplayTest(in ProcessPacketEvent<NetGameplayTest> e)
        {
            int realSenderId = e.packet.clientId;
            PacketMetadata tier = e.packet.packetMetadata;
            string text = e.message.text;

            NetBananaConsole.Error($"GAMEPLAY TEST RECEIVED [{tier}] from clientId={e.message.senderClientId}: \"{text}\"");
        }

        private void Update()
        {
            NetworkService.Tick(Time.deltaTime);

            if (Input.GetKeyDown(KeyCode.G)) { Debug.LogError("[KEY G] Sending Spawn Request"); NetworkService.SpawnRequestPacket(0, System.Numerics.Vector3.Zero, System.Numerics.Quaternion.Identity); }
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