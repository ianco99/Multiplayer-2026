using System;
using System.Collections.Generic;
using Network.Messages;

namespace Network
{
    public class PacketHandler
    {
        private static readonly Dictionary<PacketType, Func<IMessage>> _handlers = new()
        {
            { PacketType.HandshakeClient, () => new NetHandShake() },
            { PacketType.HandshakeAcknowledge, () => new NetHandshakeAcknowledge() },
            { PacketType.AddClient, () => new NetAddClient() },
            { PacketType.Ping, () => new NetPing() },
            { PacketType.Pong, () => new NetPong() },
            { PacketType.DisconnectNotify, () => new NetDisconnectNotify() }
        };
        
        public static PacketType HandlePackage(byte[] package)
        {
            int messageType = BitConverter.ToInt32(package, 0);

            if (Enum.IsDefined(typeof(PacketType), (PacketType)messageType))
            {
                return (PacketType)messageType;
            }
            return PacketType.CorruptedMessage;
        }

        public static IMessage ParsePackage(byte[] package)
        {
            int messageType = BitConverter.ToInt32(package, 0);
            
            IMessage message = _handlers[(PacketType)messageType].Invoke();
            
            message.LoadData(package);
            
            return message;
        }

        public static IMessage GetMessage(PacketType packetType, byte[] payload)
        {
            IMessage message = _handlers[packetType].Invoke();
            
            message.LoadData(payload);
            
            return message;
        }
    }
}