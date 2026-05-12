using Network;
using Network.Packets;
using System.Diagnostics;
using System.Net;

namespace Matchmaker
{
    public class Matchmaker : IReceiveData
    {
        public IPAddress ipAddress { get; set; }
        public IPAddress myIp { get; set; }
        public UdpConnection connection;

        public int port { get; set; } = 12345;
        public int portToConnect { get; set; } = 12346;
        private List<ServerInfo> activeServers = new List<ServerInfo>();
        private Dictionary<int, List<string>> clientsPerMap = new Dictionary<int, List<string>>();
        private List<string> registeredClients = new List<string>();

        public Matchmaker()
        {
            connection = new UdpConnection(port, this);

            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (IPAddress ip in host.AddressList)
            {
                if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    myIp = ip;
                    Console.WriteLine(ip);
                }
            }
        }

        private void OnError(string obj)
        {
            Console.WriteLine(obj);
        }

        ~Matchmaker()
        {
            connection.Close();
            foreach (ServerInfo server in activeServers)
            {
                server.CloseProcess();
            }
        }

        public void OnReceiveData(byte[] data, IPEndPoint ipEndpoint)
        {
            Console.WriteLine("Te escupo data.");

            NetworkPacket packet = NetworkPacket.DeserializePacket(data);

            if (packet.packetMetadata.HasFlag(PacketMetadata.Critical))
            {
                if (packet.packetType == PacketType.MatchRequest)
                {
                    NetMatchRequest matchRequest = new NetMatchRequest();
                    matchRequest.LoadData(packet.payload);

                    if (IsNameValid(matchRequest.clientName))
                    {
                        clientsPerMap[matchRequest.trackId].Add(matchRequest.clientName);
                        registeredClients.Add(matchRequest.clientName);
                    }
                    else
                    {

                    }
                }
            }
        }


        public void Tick()
        {
            if (connection != null)
            {
                connection.FlushReceiveData();
            }
        }

        private bool IsNameValid(string clientName)
        {
            for (int i = 0; i < registeredClients.Count; i++)
            {
                if (registeredClients[i] == clientName)
                {
                    Console.WriteLine("NAME ALREADY REGISTERED. DECLINE MATCH REQUEST.");
                    return false;
                }
            }

            Console.WriteLine("REGISTERED CLIENT WITH NAME " + clientName);
            return true;
        }
    }

    class ServerInfo
    {
        public static int serverCount = 0;
        private int serverId = 0;
        public int _currentPlayers;
        private int maxPlayers = 2;
        private DateTime _startTime;
        public int port;
        private Process _serverProcess;
        private IPAddress _ipAddress;
        public IPEndPoint ep;
        public List<Client> playersInServer = new List<Client>();
        public UdpConnection connection;

        public ServerInfo(DateTime startTime, int port, string serverIp, IReceiveData receiver)
        {
            _startTime = startTime;
            this.port = port;
            serverId = serverCount++;
            _serverProcess = new Process();
            _ipAddress = IPAddress.Parse(serverIp);
            _serverProcess.StartInfo.FileName = "Server.exe";
            _serverProcess.StartInfo.Arguments = $"{port}";
            _serverProcess.StartInfo.UseShellExecute = true;
            _serverProcess.StartInfo.WindowStyle = ProcessWindowStyle.Normal;
            _serverProcess.Start();
            Thread.Sleep(500);
        }

        public void CloseProcess()
        {
            _serverProcess.Close();
        }

        public void SendToServer(byte[] data)
        {
            connection.Send(data);
        }

        private void OnErrorMessage(string errorMessage)
        {
            // Console.WriteLine($"Server {serverId}:{errorMessage}");
        }

        public bool CanSendPlayer(string tag)
        {
            if (_currentPlayers >= maxPlayers)
            {
                return false;
            }

            foreach (Client player in playersInServer)
            {
                if (IsNameAlreadyInServer(player, tag))
                {
                    return false;
                }
            }
            return true;
        }

        private bool IsNameAlreadyInServer(Client player, string name)
        {
            string playerTag = player.name;
            return player.name.ToLower() == name.ToLower() || player.name.ToUpper() == name.ToUpper();
        }
    }
}