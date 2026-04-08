using Network.Packets;

public interface IMessage
{
    //Could this be achievable through reflection? Cacheing types and saving constructors?
    public void LoadData(byte[] message);   
    public PacketType GetMessageType();
    public byte[] Serialize();
    
    public void LogData();
}