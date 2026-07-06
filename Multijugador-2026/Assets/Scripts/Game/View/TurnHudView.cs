using Game.Net;
using Game.Simulation;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Messages;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    public sealed class TurnHudView : MonoBehaviour
    {
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        [SerializeField] private MatchDirector matchDirector;
        [SerializeField] private BoardInputController inputController;
        [SerializeField] private Text statusLabel;
        [SerializeField] private Text rejectLabel;
        [SerializeField] private Button endTurnButton;
        [SerializeField] private Button moveModeButton;
        [SerializeField] private Button createModeButton;
        [SerializeField] private GameObject winnerBanner;
        [SerializeField] private Text winnerLabel;

        private string lastShownRejectReason = string.Empty;
        private bool winnerShown;

        private void Start()
        {
            endTurnButton.onClick.AddListener(OnEndTurnClicked);
            moveModeButton.onClick.AddListener(OnMoveModeClicked);
            createModeButton.onClick.AddListener(OnCreateModeClicked);
            winnerBanner.SetActive(false);

            EventBus.Subscribe<ProcessPacketEvent<NetMatchWinner>>(OnDisconnectWinner);
        }

        private void OnDestroy()
        {
            if (!ServiceProvider.Instance.ContainsService<EventBus>())
                return;

            EventBus.UnSubscribe<ProcessPacketEvent<NetMatchWinner>>(OnDisconnectWinner);
        }

        private void Update()
        {
            if (matchDirector.Model == null)
                return;

            if (!matchDirector.IsMatchReady)
            {
                statusLabel.text = "Waiting for opponent...";
                endTurnButton.interactable = false;
                return;
            }

            string turnLabel = matchDirector.IsMyTurn ? "Your turn" : "Opponent's turn";
            statusLabel.text = turnLabel + " - AP: " + matchDirector.Model.actionPointsRemaining;
            endTurnButton.interactable = matchDirector.IsMyTurn;

            if (matchDirector.LastRejectReason != lastShownRejectReason)
            {
                lastShownRejectReason = matchDirector.LastRejectReason;
                rejectLabel.text = lastShownRejectReason;
            }

            if (!winnerShown && matchDirector.Model.winnerFaction != GameRules.NoWinner)
            {
                ShowWinner(matchDirector.Model.winnerFaction == matchDirector.LocalFaction);
            }
        }

        private void OnEndTurnClicked()
        {
            bool accepted = matchDirector.SubmitCommand(GameCommand.EndTurnCommand(), out string reason);
            Debug.Log("TurnHudView: End Turn clicked, accepted=" + accepted + " reason=" + reason);

            if (!string.IsNullOrEmpty(reason))
                rejectLabel.text = reason;
        }

        private void OnMoveModeClicked()
        {
            Debug.Log("TurnHudView: Move mode selected");
            inputController.SetMode(InteractionMode.Move);
        }

        private void OnCreateModeClicked()
        {
            Debug.Log("TurnHudView: Create mode selected");
            inputController.SetMode(InteractionMode.Create);
        }

        private void OnDisconnectWinner(in ProcessPacketEvent<NetMatchWinner> callback)
        {
            ShowWinner(callback.message.winnerClientId == NetworkService.MyClientId);
        }

        private void ShowWinner(bool localWon)
        {
            winnerShown = true;
            winnerBanner.SetActive(true);
            winnerLabel.text = localWon ? "Victory!" : "Defeat";
        }
    }
}
