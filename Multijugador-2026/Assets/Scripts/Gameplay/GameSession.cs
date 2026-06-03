using System.Net;

namespace Gameplay
{
    public static class GameSession
    {
        public static int TrackId;
        public static IPAddress RedirectAddress;
        public static int RedirectPort;
        public static string PlayerName;
        public static bool bootstrappedSession;
    }
}
