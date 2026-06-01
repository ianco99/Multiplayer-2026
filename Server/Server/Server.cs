using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs.Events;
using NetBanana.BaseDLL;

namespace GameServer
{
    public class Server
    {
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public Server(int port)
        {
            ServiceProvider.Instance.AddService<NetworkService>(new NetworkService());
            NetworkService.Init();
            NetworkService.LateInit();
            NetworkService.StartServer(port);
            NetworkService.EnableRelayMode();

            EventBus.Subscribe<ConsoleLogEvent>((in ConsoleLogEvent e) => Console.WriteLine("[LOG] " + e.message));
            EventBus.Subscribe<ConsoleErrorEvent>((in ConsoleErrorEvent e) => Console.WriteLine("[ERR] " + e.message));

            Console.WriteLine($"Relay server listening on port {port}");
        }

        public void Tick()
        {
            NetworkService.Tick(0.05f);
        }
    }
}
