using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
using NetBanana.Messages.ArchitecturalTypes;
using System;
using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

    [SerializeField] private TextMeshProUGUI currentTurnText;

    private int currentTurn = -1;

    private void Awake()
    {
        EventBus.Subscribe<ProcessPacketEvent<NetGameStart>>(SetUpGame);
    }

    private void SetUpGame(in ProcessPacketEvent<NetGameStart> callback)
    {
        currentTurn = 0;
    }

    private void Update()
    {
        currentTurnText.text = $"Current turn: {currentTurn}";        
    }

    public void ChangeTurn()
    {
        currentTurn = currentTurn == 0 ? 1 : 0;
    }
}