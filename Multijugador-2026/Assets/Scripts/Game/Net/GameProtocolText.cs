namespace Game.Net
{
    public static class GameProtocolText
    {
        public const string LockstepHello = "GAME_PROTOCOL_HELLO";
        public const string FactionAssignmentPrefix = "GAME_PROTOCOL_FACTIONS:";

        public static bool IsProtocolMessage(string text)
        {
            if (text == null)
                return false;

            return text == LockstepHello || text.StartsWith(FactionAssignmentPrefix);
        }

        public static string BuildFactionAssignment(int faction0ClientId, int faction1ClientId)
        {
            return FactionAssignmentPrefix + faction0ClientId + ":" + faction1ClientId;
        }

        public static bool TryParseFactionAssignment(string text, out int faction0ClientId, out int faction1ClientId)
        {
            faction0ClientId = 0;
            faction1ClientId = 0;

            if (text == null || !text.StartsWith(FactionAssignmentPrefix))
                return false;

            string payload = text.Substring(FactionAssignmentPrefix.Length);
            string[] parts = payload.Split(':');

            if (parts.Length != 2)
                return false;

            return int.TryParse(parts[0], out faction0ClientId) && int.TryParse(parts[1], out faction1ClientId);
        }
    }
}
