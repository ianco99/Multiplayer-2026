using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Net;
using Network;

public class NetworkScreen : MonoBehaviourSingleton<NetworkScreen>
{
    public Button connectBtn;
    public Button startServerBtn;
    public InputField portInputField;
    public InputField addressInputField;

    protected override void Initialize()
    {
        connectBtn.onClick.AddListener(OnConnectBtnClick);
        startServerBtn.onClick.AddListener(OnStartServerBtnClick);
    }

    void OnConnectBtnClick()
    {
        //IPAddress ipAddress = IPAddress.Parse(addressInputField.text);
        //int port = System.Convert.ToInt32(portInputField.text);

        IPAddress ipAddress = IPAddress.Parse("127.0.0.1");
        int port = System.Convert.ToInt32("5000");
        
        ClientManager.Instance.StartClient(ipAddress, port);
        ClientManager.Instance.SendFirstToServer();
        
        SwitchToChatScreen();
    }

    void OnStartServerBtnClick()
    {
        //int port = System.Convert.ToInt32(portInputField.text);
        
        int port = System.Convert.ToInt32("5000");
        
        ServerManager.Instance.StartServer(port);
        SwitchToChatScreen();
    }

    void SwitchToChatScreen()
    {
        ChatScreen.Instance.gameObject.SetActive(true);
        this.gameObject.SetActive(false);
    }
}
