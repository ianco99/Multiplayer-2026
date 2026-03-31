using System.Net;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using Network;
using UnityEngine;
using UnityEngine.UI;

public class NetworkScreen : MonoBehaviourSingleton<NetworkScreen>
{
    public Button connectBtn;
    public Button startServerBtn;
    public InputField portInputField;
    public InputField addressInputField;

    protected override void Initialize()
    {
        int a = int.MaxValue;
        byte b = 5;

        int c = a^b;

        Debug.Log($"A: {a}");
        Debug.Log($"B: {b}" );
        Debug.Log($"C: {c}" );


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
}
