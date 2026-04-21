using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.Packets;
using UnityEngine;

public interface IMessage
{
    //Could this be achievable through reflection? Cacheing types and saving constructors?
    public void LoadData(byte[] message);
    public PacketType GetMessageType();
    public byte[] Serialize();

    public void LogData();
}

public abstract class BaseMessage : IMessage
{
    public PacketType packetType;
    EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();


    public BaseMessage(PacketType packetType)
    {
        this.packetType = packetType;

        EventBus.Raise<CreatedPacketTypeClassEvent>(packetType);
    }

    public PacketType GetMessageType()
    {
        return packetType;
    }

    public abstract void LoadData(byte[] message);

    public abstract void LogData();

    public abstract byte[] Serialize();
}