using System;
using System.Net;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using Network;
using Network.packets;
using Network.Packets;
using UnityEngine;
using UnityEngine.UI;
using Random = System.Random;

public class NetworkScreen : MonoBehaviourSingleton<NetworkScreen>
{
    public Button connectBtn;
    public Button startServerBtn;
    public InputField portInputField;
    public InputField addressInputField;

    protected override void Initialize()
    {
        ServiceProvider.Instance.AddService<EventBus>(new EventBus());
        ServiceProvider.Instance.AddService<TaskScheduler>(new TaskScheduler());
        ServiceProvider.Instance.AddService<PacketFactory>(new PacketFactory());

        //Random rand = new Random();
        //for (int i = 0; i < 1024; i++)
        //{
        //    int num = rand.Next(0, 1024);
        //    byte[] datita = new byte[num];

        //    rand.NextBytes(datita);

        //    Debug.Log((NetworkPacket.ProcessChecksum(datita)));
        //}

        connectBtn.onClick.AddListener(OnConnectBtnClick);
        startServerBtn.onClick.AddListener(OnStartServerBtnClick);
    }

    void OnConnectBtnClick()
    {
        //IPAddress ipAddress = IPAddress.Parse(addressInputField.text);
        string name = portInputField.text;

        IPAddress ipAddress = IPAddress.Parse("127.0.0.1");
        int port = 5005;

        ClientManager.Instance.StartClient(ipAddress, port);
        ClientManager.Instance.SendFirstToServer(name);

        SwitchToChatScreen();
    }

    void OnStartServerBtnClick()
    {
        //int port = System.Convert.ToInt32(portInputField.text);

        int port = 5005;

        ServerManager.Instance.StartServer(port);
        SwitchToChatScreen();
    }

    void SwitchToChatScreen()
    {
        ChatScreen.Instance.gameObject.SetActive(true);
        this.gameObject.SetActive(false);
    }

    private void Update()
    {
        
    }
}