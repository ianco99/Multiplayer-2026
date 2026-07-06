using System;
using Game.Net;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Messages;
using NetBanana.Packets;
using UnityEngine.UI;

public class ChatScreen : MonoBehaviourSingleton<ChatScreen>
{
    private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
    private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

    public Text messages;
    public InputField inputMessage;

    protected override void Initialize()
    {
        inputMessage.onEndEdit.AddListener(OnEndEdit);
    }

    private void Start()
    {
        EventBus.Subscribe<ProcessPacketEvent<NetGameplayTest>>(OnChatMessageReceived);
    }

    private void OnDestroy()
    {
        if (!ServiceProvider.Instance.ContainsService<EventBus>())
            return;

        EventBus.UnSubscribe<ProcessPacketEvent<NetGameplayTest>>(OnChatMessageReceived);
    }

    private void OnChatMessageReceived(in ProcessPacketEvent<NetGameplayTest> callback)
    {
        string text = callback.message.text;

        if (GameProtocolText.IsProtocolMessage(text))
            return;

        messages.text += callback.packet.clientId + ": " + text + Environment.NewLine;
    }

    void OnEndEdit(string str)
    {
        if (inputMessage.text != "")
        {
            NetworkService.SendGameplayTest(PacketMetadata.Important, inputMessage.text);
            messages.text += "Me: " + inputMessage.text + Environment.NewLine;

            inputMessage.ActivateInputField();
            inputMessage.Select();
            inputMessage.text = "";
        }

    }

}
