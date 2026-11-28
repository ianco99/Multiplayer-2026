using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.Storage;

namespace NetBanana.Chat
{
    public sealed class BanRegistry : IService
    {
        public bool IsPersistance => true;

        private IBanStorage storage;

        public BanRegistry()
        {
            storage = new BanFileStorage(string.Empty);
        }

        public void SetFilePath(string filePath)
        {
            storage = new BanFileStorage(filePath);
        }

        public void UseDatabase(NetworkDatabase database)
        {
            storage = new BanDatabaseStorage(database);
        }

        public bool IsBanned(string name)
        {
            return storage.IsBanned(name);
        }

        public void Ban(string name, string reason)
        {
            if (storage.IsBanned(name))
                return;

            storage.Ban(name, reason);
            NetBananaConsole.Warning($"{name} banned: {reason}");
        }
    }
}
