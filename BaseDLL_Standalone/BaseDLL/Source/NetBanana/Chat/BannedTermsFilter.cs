using System.Collections.Generic;
using System.IO;
using NetBanana.Logs;

namespace NetBanana.Chat
{
    internal sealed class BannedTermsFilter
    {
        private readonly List<string> bannedTerms;

        public int TermCount => bannedTerms.Count;

        public BannedTermsFilter()
        {
            bannedTerms = new List<string>();
        }

        public void LoadFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                NetBananaConsole.Warning($"Banned terms file not found: {filePath}");
                return;
            }

            SetTerms(File.ReadAllLines(filePath));
            NetBananaConsole.Log($"Loaded {bannedTerms.Count} banned terms from {filePath}");
        }

        public void SetTerms(IReadOnlyList<string> terms)
        {
            bannedTerms.Clear();

            for (int i = 0; i < terms.Count; i++)
            {
                string normalizedTerm = Normalize(terms[i]);

                if (normalizedTerm.Length > 0)
                    bannedTerms.Add(normalizedTerm);
            }
        }

        public bool TryFindBannedTerm(string text, out string bannedTerm)
        {
            string normalizedText = Normalize(text);

            for (int i = 0; i < bannedTerms.Count; i++)
            {
                if (normalizedText.Contains(bannedTerms[i]))
                {
                    bannedTerm = bannedTerms[i];
                    return true;
                }
            }

            bannedTerm = null;
            return false;
        }

        private static string Normalize(string text)
        {
            return text == null ? string.Empty : text.Trim().ToLowerInvariant();
        }
    }
}
