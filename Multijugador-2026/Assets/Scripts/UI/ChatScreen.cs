using System.Net;
using Network;
using Network.Packets;
using UnityEngine.UI;

public class ChatScreen : MonoBehaviourSingleton<ChatScreen>
{
    public Text messages;
    public InputField inputMessage;

    protected override void Initialize()
    {
        inputMessage.onEndEdit.AddListener(OnEndEdit);

        this.gameObject.SetActive(false);

        ServerManager.Instance.OnReceiveEvent += OnReceiveDataEvent;
        ClientManager.Instance.OnReceiveEvent += OnReceiveDataEvent;
    }

    void OnReceiveDataEvent(byte[] data, IPEndPoint ep)
    {
        if (ServerManager.Instance.initialized)
        {
            //ServerManager.Instance.Broadcast(data);
        }

        messages.text += System.Text.Encoding.UTF8.GetString(data) + System.Environment.NewLine;
    }

    void OnEndEdit(string str)
    {
        if (inputMessage.text != "")
        {
            // if (ServerManager.Instance.initialized)
            // {
            //     ServerManager.Instance.Broadcast(System.Text.ASCIIEncoding.UTF8.GetBytes(inputMessage.text));
            //     messages.text += inputMessage.text + System.Environment.NewLine;
            // }
            // else
            // {
            //     ClientManager.Instance.SendToServer( inputMessage.text));
            // }

            inputMessage.ActivateInputField();
            inputMessage.Select();
            inputMessage.text = "";
        }

    }

}
