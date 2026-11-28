namespace NetBanana.Chat
{
    public interface IBanStorage
    {
        bool IsBanned(string name);
        void Ban(string name, string reason);
    }
}
