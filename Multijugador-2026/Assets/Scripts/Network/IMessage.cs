public enum MessageType
{
    CorruptedMessage = -1,
    Handshake_Client = 0,
    Handshake_Server = 1,
    ConsoleLog = 2,
    Ping = 3,
    Pong = 4,
    Disconnect = 5,
    DisconnectTimeout = 6,
}

public interface IMessage
{
    public MessageType GetMessageType();
    public byte[] Serialize();
    public void LoadData(byte[] message);
    public void LogData();
}