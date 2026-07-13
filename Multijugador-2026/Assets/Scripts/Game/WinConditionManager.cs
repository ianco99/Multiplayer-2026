using System;
using Game.Model;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Messages;
using NetBanana.Security;
using UnityEngine;

namespace Game
{
    public class WinConditionManager : MonoBehaviour
    {
        [SerializeField] private GameObject winSign;
        [SerializeField] private GameObject loseSign;
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private void Awake()
        {
            EventBus.Subscribe<CastleDestroyedEvent>(OnCastleDestroyed);
            EventBus.Subscribe<DisconnectNotifyEvent>(OnDisconnectionHandle);
            EventBus.Subscribe<ProcessPacketEvent<NetMatchWinner>>(OnWinnerHandle);

        }

        private void OnWinnerHandle(in ProcessPacketEvent<NetMatchWinner> callback)
        {
            Debug.LogError("WIN BY DISCONNECTION FROM OPPONENT");
            winSign.SetActive(true);
        }

        private void OnDisconnectionHandle(in DisconnectNotifyEvent callback)
        {
            if (callback.quitterId == -1)
            {
                //draw
                loseSign.SetActive(true);
                winSign.SetActive(true);
                Debug.LogError("DRAW BY DISCONNECTION FROM SERVER");
            }
            else
            {
                winSign.SetActive(true);
                Debug.LogError("WIN BY DISCONNECTION FROM OPPONENT");
            }
        }

        private void OnCastleDestroyed(in CastleDestroyedEvent callback)
        {
            //Lost
            if (callback.ownerClientId == NetworkService.MyClientId)
            {
                loseSign.SetActive(true);
                winSign.SetActive(false);
            }
            else
            {
                winSign.SetActive(true);
                loseSign.SetActive(false);
            }
        }
    }
}