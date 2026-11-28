using NetBanana.Matchmaking;
using NetBanana.Transport;
using RelayServer.Core;

namespace RelayServer.Udp
{
    internal static class Program
    {
        private static void Main(string[] args)
        {
            ServerLaunchArguments arguments = new ServerLaunchArguments(args);

            using (RelayServerApp relayServerApp = new RelayServerApp(arguments, TransportKind.Udp))
            {
                relayServerApp.Run();
            }
        }
    }
}
