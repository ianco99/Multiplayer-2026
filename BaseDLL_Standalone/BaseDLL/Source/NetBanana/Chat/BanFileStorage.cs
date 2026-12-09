using System;
using System.Collections.Generic;
using System.IO;

namespace NetBanana.Chat
{
    internal sealed class BanFileStorage : IBanStorage
    {
        private const char FIELD_SEPARATOR = ';';
        private const string DATE_FORMAT = "yyyy-MM-dd HH:mm:ss";

        private readonly HashSet<string> bannedNames;
        private readonly string filePath;

        public BanFileStorage(string filePath)
        {
            this.filePath = filePath;
            bannedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        public bool IsBanned(string name)
        {
            Reload();
            return bannedNames.Contains(name);
        }

        public void Ban(string name, string reason)
        {
            if (!bannedNames.Add(name) || string.IsNullOrEmpty(filePath))
                return;

            string directory = Path.GetDirectoryName(filePath);

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            File.AppendAllText(filePath, $"{name}{FIELD_SEPARATOR}{DateTime.Now.ToString(DATE_FORMAT)}{FIELD_SEPARATOR}{reason}{Environment.NewLine}");
        }

        private void Reload()
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return;

            string[] lines = File.ReadAllLines(filePath);

            for (int i = 0; i < lines.Length; i++)
            {
                string name = lines[i].Split(FIELD_SEPARATOR)[0].Trim();

                if (name.Length > 0)
                    bannedNames.Add(name);
            }
        }
    }
}
