using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
using NetBanana.Packets;

namespace NetBanana.Messages
{
    public interface IMessage
    {
        //Could this be achievable through reflection? Cacheing types and saving constructors?
        void LoadData(byte[] message);
        PacketType GetPacketType();
        byte[] Serialize();

        void LogData();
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

        public PacketType GetPacketType()
        {
            return packetType;
        }

        public abstract void LoadData(byte[] message);

        public abstract void LogData();

        public abstract byte[] Serialize();
    }
}