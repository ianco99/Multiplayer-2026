using System;
using System.Collections.Generic;
using System.IO;
using ianco99.ToolBox.Services;
using NetBanana.Logs;

namespace NetBanana.Chat
{
    public sealed class BanRegistry : IService
    {
        private const char FIELD_SEPARATOR = ';';

        public bool IsPersistance => true;

        private readonly HashSet<string> bannedNames;
        private string filePath;

        public BanRegistry()
        {
            bannedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        public void SetFilePath(string filePath)
        {
            this.filePath = filePath;
            Reload();
        }

        public bool IsBanned(string name)
        {
            Reload();
            return bannedNames.Contains(name);
        }

        public void Ban(string name, string reason)
        {
            if (!bannedNames.Add(name))
                return;

            NetBananaConsole.Warning($"{name} banned: {reason}");

            if (string.IsNullOrEmpty(filePath))
                return;

            string directory = Path.GetDirectoryName(filePath);

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            File.AppendAllText(filePath, $"{name}{FIELD_SEPARATOR}{DateTime.Now:yyyy-MM-dd HH:mm:ss}{FIELD_SEPARATOR}{reason}{Environment.NewLine}");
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
