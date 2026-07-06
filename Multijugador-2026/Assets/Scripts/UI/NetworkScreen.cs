using System.Net;
using Gameplay;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using UnityEngine;
using UnityEngine.UI;

internal sealed class NetworkScreen : MonoBehaviourSingleton<NetworkScreen>
{
    public Button connectBtn;
    public Button startServerBtn;
    public Toggle serverToggle;
    public InputField addressInputField;
    public InputField portInputField;
    public InputField usernameInputField;
    public InputField trackIdInputField;
    public NetworkStartup networkStartup;
    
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

        int trackId = 0;
        if (trackIdInputField != null && int.TryParse(trackIdInputField.text, out int parsedTrack))
            trackId = parsedTrack;
        GameSession.TrackId = trackId;

        if (serverToggle.isOn)
        {
            GameSession.RedirectAddress = ipAddress;
            GameSession.RedirectPort = port;
            GameSession.bootstrappedSession = true;
            networkStartup.ServerConnectionBootstrapper();
        }
        else
        {
        NetworkService.StartClient(ipAddress, port, GameSession.PlayerName, networkStartup.BuildAuthorityMode);
        }

        SwitchToChatScreen();
    }

    void OnStartServerBtnClick()
    {
        NetworkService.StartServer(5005);
        SwitchToChatScreen();
    }

    void SwitchToChatScreen()
    {
        ChatScreen.Instance.gameObject.SetActive(true);
        this.gameObject.SetActive(false);
    }
}
