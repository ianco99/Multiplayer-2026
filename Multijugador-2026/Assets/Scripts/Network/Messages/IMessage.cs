public enum MessageType
{
    CorruptedMessage = -1,
    Handshake_Client = 0,
    Handshake_Server = 1,
    AddClient = 10,
    ConsoleLog = 30,
    Ping = 40,
    Pong = 41,
    Disconnect = 101,
    DisconnectTimeout = 102,
}

public interface IMessage
{
    //Could this be achievable through reflection? Cacheing types and saving constructors?
    public void LoadData(byte[] message);   
    public MessageType GetMessageType();
    public byte[] Serialize();
    
    public void LogData();
}