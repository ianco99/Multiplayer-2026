using System.Net;
using Gameplay;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using UnityEngine.UI;

public class NetworkScreen : MonoBehaviourSingleton<NetworkScreen>
{
    public Button connectBtn;
    public Button startServerBtn;
    public InputField addressInputField;
    public InputField portInputField;
    public InputField usernameInputField;

    NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
    protected override void Initialize()
    {
        connectBtn.onClick.AddListener(OnConnectBtnClick);
        startServerBtn.onClick.AddListener(OnStartServerBtnClick);
    }

    void OnConnectBtnClick()
    {
        IPAddress ipAddress = IPAddress.Parse(addressInputField.text);
        int port = int.Parse(portInputField.text);
        GameSession.PlayerName = usernameInputField.text;
        NetworkService.StartClient(ipAddress, port, usernameInputField.text);
        SwitchToChatScreen();
    }

    void OnStartServerBtnClick()
    {
        int port = 5005;

        NetworkService.StartServer(port);
        SwitchToChatScreen();
    }

    void SwitchToChatScreen()
    {
        ChatScreen.Instance.gameObject.SetActive(true);
        this.gameObject.SetActive(false);
    }
}