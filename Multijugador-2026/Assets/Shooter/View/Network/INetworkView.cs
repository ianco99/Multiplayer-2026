namespace Shooter.View.Network
{
    public interface INetworkView
    {
        void Bind(uint networkID, object model);
        void Unbind();
    }
}
