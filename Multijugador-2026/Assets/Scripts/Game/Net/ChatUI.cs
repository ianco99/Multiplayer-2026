using System.Collections.Generic;
using System.Text;
using Gameplay;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Messages;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Net
{
    public sealed class ChatUI : MonoBehaviour
    {
        private const int MAX_LINES = 20;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        [SerializeField] private InputField inputField;
        [SerializeField] private Text chatLog;
        [SerializeField] private Button sendButton;

        private readonly List<string> lines = new List<string>();

        private void Awake()
        {
            EventBus.Subscribe<ProcessPacketEvent<NetChat>>(OnChatReceived);
        }

        private void Start()
        {
            if (sendButton != null)
                sendButton.onClick.AddListener(Send);

            if (inputField != null)
                inputField.onSubmit.AddListener(OnSubmit);

            Render();
        }

        private void OnDestroy()
        {
            if (!ServiceProvider.Instance.ContainsService<EventBus>())
                return;

            EventBus.UnSubscribe<ProcessPacketEvent<NetChat>>(OnChatReceived);
        }

        private void OnSubmit(string value)
        {
            Send();
        }

        private void Send()
        {
            if (inputField == null || string.IsNullOrEmpty(inputField.text))
                return;

            string text = inputField.text;

            NetworkService.SendChat(GameSession.PlayerName, text);

            AppendLine(NetworkService.MyClientId, GameSession.PlayerName, text);

            inputField.text = string.Empty;
            inputField.ActivateInputField();
        }

        private void OnChatReceived(in ProcessPacketEvent<NetChat> callback)
        {
            AppendLine(callback.message.senderClientId, callback.message.senderName, callback.message.text);
        }

        private void AppendLine(int senderClientId, string senderName, string text)
        {
            string displayName = string.IsNullOrEmpty(senderName) ? $"Client {senderClientId}" : senderName;

            lines.Add($"[{displayName}]: {text}");

            while (lines.Count > MAX_LINES)
            {
                lines.RemoveAt(0);
            }

            Render();
        }

        private void Render()
        {
            if (chatLog == null)
                return;

            StringBuilder builder = new StringBuilder();

            for (int i = 0; i < lines.Count; i++)
            {
                if (i > 0)
                    builder.Append('\n');

                builder.Append(lines[i]);
            }

            chatLog.text = builder.ToString();
        }
    }
}
