using System.Collections.Generic;
using System.Text;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Chat;
using NetBanana.Chat.Events;
using Shooter.View.Network;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Shooter.View.UI
{
    public sealed class ChatView : MonoBehaviour, INetworkView
    {
        private const int SORTING_ORDER = 20;
        private const float FONT_SIZE = 22f;
        private const int MAX_LINES = 8;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private readonly List<string> lines = new List<string>();
        private readonly StringBuilder logBuilder = new StringBuilder();
        private NetworkChat chat;
        private Canvas canvas;
        private TextMeshProUGUI logText;
        private TMP_InputField inputField;
        private InputAction openChatAction;

        public void Bind(uint networkID, object model)
        {
            chat = model as NetworkChat;
            UIFactoryView uiFactory = new UIFactoryView();
            canvas = uiFactory.CreateCanvas("Chat", transform, SORTING_ORDER);
            logText = uiFactory.CreateText(canvas.transform, "Log", new Vector2(0.01f, 0.2f), new Vector2(0.35f, 0.5f), FONT_SIZE, TextAlignmentOptions.BottomLeft);
            inputField = uiFactory.CreateInputField(canvas.transform, "Message", new Vector2(0.01f, 0.15f), new Vector2(0.35f, 0.19f), FONT_SIZE, "Press Enter to chat");
            inputField.onSubmit.AddListener(OnMessageSubmitted);

            openChatAction = new InputAction("Open Chat", InputActionType.Button, "<Keyboard>/enter");
            openChatAction.AddBinding("<Keyboard>/t");
            openChatAction.Enable();

            EventBus.SubscribeOnlyMainThread<ChatMessagePublishedEvent>(OnChatMessagePublished);
        }

        public void Unbind()
        {
            if (chat == null)
                return;

            EventBus.UnsubscribeOnlyMainThread<ChatMessagePublishedEvent>(OnChatMessagePublished);
            inputField.onSubmit.RemoveListener(OnMessageSubmitted);
            openChatAction.Dispose();
            chat = null;
        }

        private void Update()
        {
            if (chat == null || EventSystem.current == null)
                return;

            if (openChatAction.WasPressedThisFrame() && EventSystem.current.currentSelectedGameObject != inputField.gameObject)
            {
                inputField.ActivateInputField();
                EventSystem.current.SetSelectedGameObject(inputField.gameObject);
            }
        }

        private void OnMessageSubmitted(string text)
        {
            string message = text.Trim();
            inputField.text = string.Empty;
            inputField.DeactivateInputField();

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            if (message.Length > 0)
                chat.Submit(message);
        }

        private void OnChatMessagePublished(in ChatMessagePublishedEvent chatMessagePublishedEvent)
        {
            lines.Add($"<b>{chatMessagePublishedEvent.senderName}</b>: {chatMessagePublishedEvent.text}");

            while (lines.Count > MAX_LINES)
            {
                lines.RemoveAt(0);
            }

            logBuilder.Clear();

            for (int i = 0; i < lines.Count; i++)
            {
                logBuilder.AppendLine(lines[i]);
            }

            logText.text = logBuilder.ToString();
        }
    }
}
