namespace NetBanana
{
    public interface INetworkObject
    {
        int NetworkId { get; set; }
        int OwnerClientId { get; set; }
        int TypeId { get; }
        byte[] SerializeInitialState();
        void LoadInitialState(byte[] data);
    }
}
