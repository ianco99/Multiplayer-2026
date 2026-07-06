using System.Collections.Generic;
using System.Net;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Messages;
using NetBanana.Packets;
using UnityEngine;
using UnityEngine.UI;

namespace Testing
{
    public sealed class TestHudController : MonoBehaviour
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        private const int BurstCount = 20;
        private const int MaxLogLines = 20;
        private const float EntityRowHeight = 150f;

        [SerializeField] private TestSpawnCoordinator spawnCoordinator;

        [SerializeField] private Text myClientIdLabel;
        [SerializeField] private Text roleLabel;
        [SerializeField] private Text authorityLabel;
        [SerializeField] private Text relayLabel;
        [SerializeField] private Text connectionsLabel;

        [SerializeField] private InputField addressField;
        [SerializeField] private InputField portField;
        [SerializeField] private InputField usernameField;
        [SerializeField] private Button clientAuthModeButton;
        [SerializeField] private Button serverAuthModeButton;
        [SerializeField] private Text selectedModeLabel;
        [SerializeField] private Button startServerButton;
        [SerializeField] private Button connectClientButton;

        [SerializeField] private Button spawnButton;
        [SerializeField] private Button despawnButton;
        [SerializeField] private Text spawnCountLabel;
        [SerializeField] private RectTransform entityListContent;

        [SerializeField] private Button simpleButton;
        [SerializeField] private Button sortableButton;
        [SerializeField] private Button importantButton;
        [SerializeField] private Button importantSortableButton;
        [SerializeField] private Button criticalButton;
        [SerializeField] private Button criticalEncryptedButton;
        [SerializeField] private Button burstButton;
        [SerializeField] private Text receivedLogText;

        [SerializeField] private Text trafficLogText;

        private NetworkAuthorityMode selectedMode = NetworkAuthorityMode.ClientAuthoritative;
        private PacketMetadata selectedBurstTier = PacketMetadata.Sortable;
        private bool networkStarted = false;

        private readonly List<string> receivedLogLines = new List<string>();
        private int receivedLogCounter = 0;

        private readonly Dictionary<string, int> messageTypeCounts = new Dictionary<string, int>();
        private readonly Dictionary<TestNetEntity, EntityCardWidgets> entityCards = new Dictionary<TestNetEntity, EntityCardWidgets>();

        private sealed class EntityCardWidgets
        {
            public Text info;
        }

        void Awake()
        {
            clientAuthModeButton.onClick.AddListener(() => SetMode(NetworkAuthorityMode.ClientAuthoritative));
            serverAuthModeButton.onClick.AddListener(() => SetMode(NetworkAuthorityMode.ServerAuthoritative));
            startServerButton.onClick.AddListener(OnStartServerClicked);
            connectClientButton.onClick.AddListener(OnConnectClientClicked);

            spawnButton.onClick.AddListener(() => spawnCoordinator.RequestSpawn());
            despawnButton.interactable = false;

            simpleButton.onClick.AddListener(() => SendTier(PacketMetadata.Simple));
            sortableButton.onClick.AddListener(() => SendTier(PacketMetadata.Sortable));
            importantButton.onClick.AddListener(() => SendTier(PacketMetadata.Important));
            importantSortableButton.onClick.AddListener(() => SendTier(PacketMetadata.ImportantSortable));
            criticalButton.onClick.AddListener(() => SendTier(PacketMetadata.Critical));
            criticalEncryptedButton.onClick.AddListener(() => SendTier(PacketMetadata.CriticalEncrypted));
            burstButton.onClick.AddListener(OnBurstClicked);

            UpdateModeLabel();
        }

        void Start()
        {
            EventBus.Subscribe<ProcessPacketEvent<NetGameplayTest>>(OnGameplayTestReceived);
            EventBus.Subscribe<ProcessPacketEvent<NetSpawnRequest>>(OnSpawnRequestTraffic);
            EventBus.Subscribe<ProcessPacketEvent<NetSpawnApproval>>(OnSpawnApprovalTraffic);
            EventBus.Subscribe<ProcessPacketEvent<NetHandshakeAcknowledge>>(OnHandshakeAckTraffic);
        }

        void OnDestroy()
        {
            if (!ServiceProvider.Instance.ContainsService<EventBus>())
                return;

            EventBus.UnSubscribe<ProcessPacketEvent<NetGameplayTest>>(OnGameplayTestReceived);
            EventBus.UnSubscribe<ProcessPacketEvent<NetSpawnRequest>>(OnSpawnRequestTraffic);
            EventBus.UnSubscribe<ProcessPacketEvent<NetSpawnApproval>>(OnSpawnApprovalTraffic);
            EventBus.UnSubscribe<ProcessPacketEvent<NetHandshakeAcknowledge>>(OnHandshakeAckTraffic);
        }

        void Update()
        {
            simpleButton.interactable = networkStarted;
            sortableButton.interactable = networkStarted;
            importantButton.interactable = networkStarted;
            importantSortableButton.interactable = networkStarted;
            criticalButton.interactable = networkStarted;
            criticalEncryptedButton.interactable = networkStarted;
            burstButton.interactable = networkStarted;

            RefreshSpawnPanel();
            RefreshEntityCards();

            if (!networkStarted)
                return;

            RefreshInfoPanel();
        }

        private void RefreshInfoPanel()
        {
            myClientIdLabel.text = $"My Client Id: {NetworkService.MyClientId}";
            roleLabel.text = $"Role: {(NetworkService.IsServer ? "SERVER" : "CLIENT")}";
            authorityLabel.text = $"Authority Mode: {NetworkService.AuthorityMode}";
            relayLabel.text = $"Relay Mode: {NetworkService.IsRelayMode}";

            int count = 0;
            string ids = "";
            foreach (int id in NetworkService.Connections.Keys)
            {
                if (count > 0)
                    ids += ", ";

                ids += id;
                count++;
            }

            connectionsLabel.text = $"Connections ({count}): {ids}";
        }

        private void RefreshSpawnPanel()
        {
            spawnButton.interactable = networkStarted && !NetworkService.IsServer;
            spawnCountLabel.text = $"Spawned Entities: {spawnCoordinator.Spawned.Count}";
        }

        private void SetMode(NetworkAuthorityMode mode)
        {
            selectedMode = mode;
            UpdateModeLabel();
        }

        private void UpdateModeLabel()
        {
            selectedModeLabel.text = $"Selected Mode For Connecting: {selectedMode}";
        }

        private int ParsePortOrDefault()
        {
            if (portField != null && int.TryParse(portField.text, out int parsed))
                return parsed;

            return 5005;
        }

        private void OnStartServerClicked()
        {
            int port = ParsePortOrDefault();
            NetworkService.StartServer(port, selectedMode);
            networkStarted = true;
        }

        private void OnConnectClientClicked()
        {
            string addressText = string.IsNullOrEmpty(addressField.text) ? "127.0.0.1" : addressField.text;
            IPAddress address = IPAddress.Parse(addressText);
            int port = ParsePortOrDefault();
            string name = string.IsNullOrEmpty(usernameField.text) ? $"TestPeer{Random.Range(0, 9999)}" : usernameField.text;

            NetworkService.StartClient(address, port, name, selectedMode);
            networkStarted = true;
        }

        private void SendTier(PacketMetadata tier)
        {
            selectedBurstTier = tier;

            switch (tier)
            {
                case PacketMetadata.Simple:
                    NetworkService.SimplePacket();
                    break;
                case PacketMetadata.Sortable:
                    NetworkService.SortablePacket();
                    break;
                case PacketMetadata.Important:
                    NetworkService.ImportantPacket();
                    break;
                case PacketMetadata.ImportantSortable:
                    NetworkService.ImportantSortablePacket();
                    break;
                case PacketMetadata.Critical:
                    NetworkService.CriticalPacket();
                    break;
                case PacketMetadata.CriticalEncrypted:
                    NetworkService.CriticalEncryptedPacket();
                    break;
            }
        }

        private void OnBurstClicked()
        {
            for (int i = 0; i < BurstCount; i++)
                NetworkService.SendGameplayTest(selectedBurstTier, $"burst seq {i}");
        }

        private void OnGameplayTestReceived(in ProcessPacketEvent<NetGameplayTest> callback)
        {
            receivedLogCounter++;
            string line = $"[{callback.packet.packetMetadata}] from={callback.packet.clientId} \"{callback.message.text}\" rx#{receivedLogCounter}";
            AppendReceivedLog(line);
            IncrementTrafficCount("NetGameplayTest");
        }

        private void OnSpawnRequestTraffic(in ProcessPacketEvent<NetSpawnRequest> callback)
        {
            IncrementTrafficCount("NetSpawnRequest");
        }

        private void OnSpawnApprovalTraffic(in ProcessPacketEvent<NetSpawnApproval> callback)
        {
            IncrementTrafficCount("NetSpawnApproval");
        }

        private void OnHandshakeAckTraffic(in ProcessPacketEvent<NetHandshakeAcknowledge> callback)
        {
            IncrementTrafficCount("NetHandshakeAcknowledge");
        }

        private void AppendReceivedLog(string line)
        {
            receivedLogLines.Add(line);

            while (receivedLogLines.Count > MaxLogLines)
                receivedLogLines.RemoveAt(0);

            string joined = "";
            foreach (string entry in receivedLogLines)
                joined += entry + "\n";

            receivedLogText.text = joined;
        }

        private void IncrementTrafficCount(string typeName)
        {
            if (!messageTypeCounts.ContainsKey(typeName))
                messageTypeCounts[typeName] = 0;

            messageTypeCounts[typeName]++;

            string joined = "";
            foreach (KeyValuePair<string, int> pair in messageTypeCounts)
                joined += $"{pair.Key}: {pair.Value}\n";

            trafficLogText.text = joined;
        }

        private void RefreshEntityCards()
        {
            foreach (TestNetEntity entity in spawnCoordinator.Spawned)
                EnsureCardFor(entity);

            foreach (KeyValuePair<TestNetEntity, EntityCardWidgets> pair in entityCards)
            {
                TestNetEntity entity = pair.Key;
                EntityCardWidgets widgets = pair.Value;

                if (entity == null)
                    continue;

                string idLabel = entity.hasNetId ? $"netId={entity.netId}" : $"server-local #{entity.netId}";
                string authorityText = entity.CanMutate ? "<color=#55ff55>MAY MUTATE</color>" : "<color=#ff5555>READ-ONLY</color>";

                widgets.info.text =
                    $"{idLabel}  owner={entity.ownerClientId}  mine={entity.IsMine}  {authorityText}\n" +
                    $"int={entity.syncInt} float={entity.syncFloat:F2} bool={entity.syncBool} enum={entity.syncEnum} str=\"{entity.syncString}\"\n" +
                    $"list[{entity.syncList.Count}] dict[{entity.syncDict.Count}] rpc#={entity.rpcReceivedCount}";
            }
        }

        private void EnsureCardFor(TestNetEntity entity)
        {
            if (entityCards.ContainsKey(entity))
                return;

            int index = entityCards.Count;
            float yOffset = -(index * EntityRowHeight);

            GameObject row = new GameObject($"EntityCard_{index}", typeof(RectTransform));
            row.transform.SetParent(entityListContent, false);
            RectTransform rowRect = row.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.anchoredPosition = new Vector2(0f, yOffset);
            rowRect.sizeDelta = new Vector2(0f, EntityRowHeight);

            Text info = TestUiWidgets.CreateText(row.transform, "Info", "", new Vector2(10f, 0f), new Vector2(760f, 80f), 14, TextAnchor.UpperLeft);
            info.horizontalOverflow = HorizontalWrapMode.Wrap;
            info.verticalOverflow = VerticalWrapMode.Overflow;

            float buttonWidth = 80f;
            float buttonHeight = 28f;
            float buttonY = -85f;
            float buttonX = 10f;
            float spacing = 3f;

            CreateEntityButton(row.transform, "IncInt", "+Int", ref buttonX, buttonY, buttonWidth, buttonHeight, spacing, () => entity.IncrementInt());
            CreateEntityButton(row.transform, "AdjFloat", "+Flt", ref buttonX, buttonY, buttonWidth, buttonHeight, spacing, () => entity.AdjustFloat(1f));
            CreateEntityButton(row.transform, "ToggleBool", "Bool", ref buttonX, buttonY, buttonWidth, buttonHeight, spacing, () => entity.ToggleBool());
            CreateEntityButton(row.transform, "CycleEnum", "Enum", ref buttonX, buttonY, buttonWidth, buttonHeight, spacing, () => entity.CycleEnum());
            CreateEntityButton(row.transform, "ListAdd", "L+", ref buttonX, buttonY, buttonWidth, buttonHeight, spacing, () => entity.AddListElement());
            CreateEntityButton(row.transform, "ListRemove", "L-", ref buttonX, buttonY, buttonWidth, buttonHeight, spacing, () => entity.RemoveListElement());
            CreateEntityButton(row.transform, "DictAdd", "D+", ref buttonX, buttonY, buttonWidth, buttonHeight, spacing, () => entity.AddDictElement());
            CreateEntityButton(row.transform, "DictRemove", "D-", ref buttonX, buttonY, buttonWidth, buttonHeight, spacing, () => entity.RemoveDictElement());
            CreateEntityButton(row.transform, "Ping", "Ping", ref buttonX, buttonY, buttonWidth, buttonHeight, spacing, () => entity.FirePingRpc());
            CreateEntityButton(row.transform, "Flash", "Flash", ref buttonX, buttonY, buttonWidth, buttonHeight, spacing, () => entity.FireFlashRpc());

            entityCards[entity] = new EntityCardWidgets { info = info };

            entityListContent.sizeDelta = new Vector2(entityListContent.sizeDelta.x, entityCards.Count * EntityRowHeight);
        }

        private static void CreateEntityButton(Transform parent, string name, string label, ref float x, float y, float width, float height, float spacing, UnityEngine.Events.UnityAction onClick)
        {
            Button button = TestUiWidgets.CreateButton(parent, name, label, new Vector2(x, y), new Vector2(width, height));
            button.onClick.AddListener(onClick);
            x += width + spacing;
        }
    }
}
