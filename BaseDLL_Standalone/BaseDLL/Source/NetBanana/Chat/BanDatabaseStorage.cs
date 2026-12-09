using NetBanana.Storage;

namespace NetBanana.Chat
{
    internal sealed class BanDatabaseStorage : IBanStorage
    {
        private readonly NetworkDatabase database;

        public BanDatabaseStorage(NetworkDatabase database)
        {
            this.database = database;
        }

        public bool IsBanned(string name) => database.IsBanned(name);

        public void Ban(string name, string reason)
        {
            database.Ban(name, reason);
        }
    }
}
