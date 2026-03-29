using System;
using System.Collections.Generic;
using Network.Messages;

namespace Network
{
    public class PackageHandler
    {
        private static readonly Dictionary<MessageType, Func<IMessage>> _handlers = new()
        {
            { MessageType.HandshakeClient, () => new NetHandShake() },
            { MessageType.HandshakeAcknowledge, () => new NetHandshakeAcknowledge() },
            { MessageType.AddClient, () => new NetAddClient() },
            { MessageType.Ping, () => new NetPing() },
            { MessageType.Pong, () => new NetPong() },
            { MessageType.DisconnectNotify, () => new NetDisconnectNotify() }
        };
        
        public static MessageType HandlePackage(byte[] package)
        {
            int messageType = BitConverter.ToInt32(package, 0);

            if (Enum.IsDefined(typeof(MessageType), (MessageType)messageType))
            {
                return (MessageType)messageType;
            }
            return MessageType.CorruptedMessage;
        }

        public static IMessage ParsePackage(byte[] package)
        {
            int messageType = BitConverter.ToInt32(package, 0);
            
            IMessage message = _handlers[(MessageType)messageType].Invoke();
            
            message.LoadData(package);
            
            return message;
        }
    }
}