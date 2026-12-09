namespace NetBanana.Chat
{
    internal interface IBanStorage
    {
        bool IsBanned(string name);
        void Ban(string name, string reason);
    }
}
