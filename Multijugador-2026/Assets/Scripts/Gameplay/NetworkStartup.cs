using System;
using System.Collections;
using System.Collections.Generic;
using BaseDLL.Source.BaseDLL.Events;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Network;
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
        [SerializeField] private GameObject[] carPrefabs;
        [SerializeField] private GameObject itemBoxPrefab;
        [SerializeField] private GameObject bananaPrefab;
        [SerializeField] private GameObject oilPatchPrefab;
        [SerializeField] private GameObject bulletPrefab;
        [SerializeField] private Transform[] itemBoxSpawns;

        private bool _raceStarted = false;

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
                RegisterGameplayTypes();
                return;
            }

            if (IsGameServer)
            {
                EventBus.Subscribe<ProcessPacketEvent<NetHandshakeAcknowledge>>(HandshakeAckReceived);
                StartCoroutine(StartConnectionFlow());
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
        }

        private void RegisterGameplayTypes()
        {
            NetworkService.RegisterPacketType(NetCarState.ID, new NetCarState(), new CarStateHandler());
            NetworkService.RegisterPacketType(NetRaceStart.ID, new NetRaceStart(), new RaceStartHandler());
            NetworkService.RegisterPacketType(NetLapCompleted.ID, new NetLapCompleted(), new LapCompletedHandler());
            NetworkService.RegisterPacketType(NetRaceFinished.ID, new NetRaceFinished(), new RaceFinishedHandler());
            NetworkService.RegisterPacketType(NetItemBoxClaim.ID, new NetItemBoxClaim(), new ItemBoxClaimHandler());
            NetworkService.RegisterPacketType(NetItemAwarded.ID, new NetItemAwarded(), new ItemAwardedHandler());
            NetworkService.RegisterPacketType(NetUseItem.ID, new NetUseItem(), new UseItemHandler());
            NetworkService.RegisterPacketType(NetCarEffect.ID, new NetCarEffect(), new CarEffectHandler());

            NetworkFactory networkFactory = ServiceProvider.Instance.GetService<NetworkFactory>();
            networkFactory.RegisterObjectType(1, (networkId, ownerClientId, state) =>
            {
                if (carPrefabs == null || carPrefabs.Length == 0)
                    return new CarNetworkData(networkId, ownerClientId);
                int prefabIndex = networkId % 2;
                if (prefabIndex >= carPrefabs.Length) prefabIndex = 0;
                Vector3 spawnPos = NetPlayerCar.GetSpawnPosition(networkId);
                GameObject go = Instantiate(carPrefabs[prefabIndex], spawnPos, Quaternion.identity);
                NetPlayerCar car = go.GetComponent<NetPlayerCar>();
                car.NetworkId = networkId;
                car.OwnerClientId = ownerClientId;
                car.Initialize();
                return car;
            });

            networkFactory.RegisterObjectType(2, (networkId, ownerClientId, state) =>
            {
                if (itemBoxPrefab == null) return new CarNetworkData(networkId, ownerClientId);
                GameObject go = Instantiate(itemBoxPrefab);
                NetItemBox box = go.GetComponent<NetItemBox>();
                box.NetworkId = networkId;
                box.OwnerClientId = ownerClientId;
                box.LoadInitialState(state);
                return box;
            });

            networkFactory.RegisterObjectType(3, (networkId, ownerClientId, state) =>
            {
                if (bananaPrefab == null) return new CarNetworkData(networkId, ownerClientId);
                GameObject go = Instantiate(bananaPrefab);
                NetBanana banana = go.GetComponent<NetBanana>();
                banana.NetworkId = networkId;
                banana.OwnerClientId = ownerClientId;
                banana.LoadInitialState(state);
                return banana;
            });

            networkFactory.RegisterObjectType(4, (networkId, ownerClientId, state) =>
            {
                if (oilPatchPrefab == null) return new CarNetworkData(networkId, ownerClientId);
                GameObject go = Instantiate(oilPatchPrefab);
                NetOilPatch oil = go.GetComponent<NetOilPatch>();
                oil.NetworkId = networkId;
                oil.OwnerClientId = ownerClientId;
                oil.LoadInitialState(state);
                return oil;
            });

            networkFactory.RegisterObjectType(5, (networkId, ownerClientId, state) =>
            {
                if (bulletPrefab == null) return new CarNetworkData(networkId, ownerClientId);
                GameObject go = Instantiate(bulletPrefab);
                NetBullet bullet = go.GetComponent<NetBullet>();
                bullet.NetworkId = networkId;
                bullet.OwnerClientId = ownerClientId;
                bullet.LoadInitialState(state);
                return bullet;
            });
        }

        private void OnHandshakeAcknowledged(in ProcessPacketEvent<NetHandshakeAcknowledge> e)
        {
            if (IsServer || IsGameServer) return;
            NetworkService.SendMatchRequest(GameSession.PlayerName, GameSession.TrackId);
        }

        private void OnServerRedirect(in ProcessPacketEvent<NetServerRedirect> e)
        {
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

            if (NetworkService.IsServer)
            {
                NetworkService.RelayGameplayTest(tier, realSenderId, text);
                NetBananaConsole.Error($"RELAY [{tier}] from clientId={realSenderId}: \"{text}\"");
                return;
            }

            NetBananaConsole.Error($"GAMEPLAY TEST RECEIVED [{tier}] from clientId={e.message.senderClientId}: \"{text}\"");
        }

        private void SpawnItemBoxes()
        {
            if (itemBoxSpawns == null) return;
            NetworkFactory nf = ServiceProvider.Instance.GetService<NetworkFactory>();
            for (int i = 0; i < itemBoxSpawns.Length; i++)
            {
                if (itemBoxSpawns[i] == null) continue;
                Vector3 pos = itemBoxSpawns[i].position;
                List<byte> stateBytes = new List<byte>();
                stateBytes.AddRange(BitConverter.GetBytes(pos.x));
                stateBytes.AddRange(BitConverter.GetBytes(pos.y));
                stateBytes.AddRange(BitConverter.GetBytes(pos.z));
                nf.ServerSpawn(2, -1, stateBytes.ToArray());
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
                    new PacketType(NetRaceStart.ID),
                    PacketMetadata.Critical,
                    connections[i].Key,
                    Array.Empty<byte>());
                NetworkService.SendToConnection(packet, connections[i].Value.ipEndPoint);
            }
        }

        private void Update()
        {
            NetworkService.Tick(Time.deltaTime);

            if (IsServer && !_raceStarted && NetworkService.Connections.Count >= 2)
            {
                _raceStarted = true;
                SpawnItemBoxes();
                BroadcastRaceStart();
            }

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
