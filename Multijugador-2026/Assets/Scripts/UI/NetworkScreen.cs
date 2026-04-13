using System.Net;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using UnityEngine.UI;

public class NetworkScreen : MonoBehaviourSingleton<NetworkScreen>
{
    public Button connectBtn;
    public Button startServerBtn;
    public InputField portInputField;
    public InputField addressInputField;

    NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
    protected override void Initialize()
    {
        connectBtn.onClick.AddListener(OnConnectBtnClick);
        startServerBtn.onClick.AddListener(OnStartServerBtnClick);
    }

    void OnConnectBtnClick()
    {
        //IPAddress ipAddress = IPAddress.Parse(addressInputField.text);
        string name = portInputField.text;

        IPAddress ipAddress = IPAddress.Parse("127.0.0.1");
        int port = 5005;

        NetworkService.StartClient(ipAddress, port, name);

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