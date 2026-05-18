using GameServer;
using ianco99.ToolBox.Services;

namespace GameServer
{
    public class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Relay Server starting");

            int port = 5005;
            if (args.Length >= 1 && int.TryParse(args[0], out int parsedPort))
                port = parsedPort;

            Server server = new Server(port);

            while (true)
            {
                Thread.Sleep(50);
                server.Tick();
            }
        }
    }
}
