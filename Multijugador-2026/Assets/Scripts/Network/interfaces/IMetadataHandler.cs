namespace Network.interfaces
{
    public interface IMetadataHandler<TReceivePacketEvent>
    {
        public void Handle(in TReceivePacketEvent receivePacketEvent);
    }
}
