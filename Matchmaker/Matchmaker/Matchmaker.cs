using BaseDLL.Source.BaseDLL.Events;
using NetBanana.Logs.Events;
using NetBanana;
using NetBanana.BaseDLL;
using NetBanana.Messages;
using NetBanana.Packets;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using ianco99.ToolBox.Services;
using ianco99.ToolBox.Events;

namespace Matchmaker
{
    public class Matchmaker
    {
        public IPAddress ipAddress { get; set; }
        public IPAddress myIp { get; set; }
        public UdpConnection connection;

        public int MATCHMAKERPORT { get; set; } = 12343;
        public int SERVERPORT { get; set; } = 12346;
        private Dictionary<int, List<string>> clientsPerMap = new Dictionary<int, List<string>>();
        private List<string> registeredClients = new List<string>();
        private Dictionary<string, IPEndPoint> nameToIp = new Dictionary<string, IPEndPoint>();

        private List<ServerInfo> activeServers = new List<ServerInfo>();

        private readonly string serverExePath =
            Environment.GetEnvironmentVariable("RELAY_SERVER_EXE")
            ?? @"..\..\..\Server\Server\bin\Release\net8.0\Server.exe";

        //Path is outPath\ServerBuild\ServerBuild.exe

        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        

        public Matchmaker()
        {
            clientsPerMap.Add(0, new List<string>());
            clientsPerMap.Add(1, new List<string>());

            NetworkService networkService = new NetworkService(); 

            ServiceProvider.Instance.AddService<NetworkService>(networkService);

            NetworkService.Init();

            NetworkService.LateInit();

            NetworkService.StartServer(MATCHMAKERPORT);

            ServiceProvider.Instance.GetService<EventBus>().Subscribe<ProcessPacketEvent<NetMatchRequest>>(OnMatchRequest);
            ServiceProvider.Instance.GetService<EventBus>().Subscribe<ConsoleLogEvent>((in ConsoleLogEvent e) => Console.WriteLine("[LOG] " + e.message));
            ServiceProvider.Instance.GetService<EventBus>().Subscribe<ConsoleErrorEvent>((in ConsoleErrorEvent e) => Console.WriteLine("[ERR] " + e.message));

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

        private void OnMatchRequest(in ProcessPacketEvent<NetMatchRequest> callback)
        {
            if (!callback.packet.packetMetadata.HasFlag(PacketMetadata.Critical)) return;
            if (callback.packet.packetType != PacketType.MatchRequest) return;

            if (!NetworkService.Connections.TryGetValue(callback.packet.clientId, out Client sender))
            {
                Console.WriteLine($"MatchRequest from unknown clientId={callback.packet.clientId}; ignoring.");
                return;
            }
            IPEndPoint senderIp = sender.ipEndPoint;

            NetMatchRequest matchRequest = callback.message;
            string name = matchRequest.clientName;
            int trackId = matchRequest.trackId;

            if (!IsNameValid(name))
            {
                NetworkService.SendMatchRequestRejected("Name already taken", callback.packet.clientId, senderIp);

                NetworkService.RemoveClient(senderIp, false);

                ServerManager sm = ServiceProvider.Instance.GetService<ServerManager>();
                if (sm._ipToId.ContainsKey(senderIp))
                {
                    int rejectedId = sm._ipToId[senderIp];
                    sm.Clients.Remove(rejectedId);
                    sm._ipToId.Remove(senderIp);
                }
                return;
            }

            registeredClients.Add(name);
            nameToIp[name] = senderIp;
            if (!clientsPerMap.ContainsKey(trackId))
            {
                clientsPerMap[trackId] = new List<string>();
            }
            clientsPerMap[trackId].Add(name);

            Console.WriteLine($"QUEUED {name} on track {trackId} ({clientsPerMap[trackId].Count}/2)");
        }

        private void OnError(string obj)
        {
            Console.WriteLine(obj);
        }

        ~Matchmaker()
        {
            if (connection != null)
                connection.Close();
            foreach (ServerInfo server in activeServers)
            {
                server.CloseProcess();
            }
        }

        public void Tick()
        {
            NetworkService.Tick(0f);

            List<int> trackIds = new List<int>(clientsPerMap.Keys);
            for (int i = 0; i < trackIds.Count; i++)
            {
                int trackId = trackIds[i];
                while (clientsPerMap[trackId].Count >= 2)
                {
                    string p1 = clientsPerMap[trackId][0];
                    string p2 = clientsPerMap[trackId][1];
                    clientsPerMap[trackId].RemoveRange(0, 2);
                    int newPort = CreateNewServer(trackId);
                    SendRedirect(p1, newPort);
                    SendRedirect(p2, newPort);
                }
            }
        }

        private int CreateNewServer(int trackId)
        {
            int newPort = SERVERPORT + ServerInfo.serverCount;

            Console.WriteLine($"SPAWNING SERVER port={newPort} track={trackId} exe={serverExePath}");

            ServerInfo info = new ServerInfo(
                DateTime.UtcNow,
                newPort,
                myIp.ToString(),
                trackId,
                serverExePath);
            activeServers.Add(info);

            Console.WriteLine($"SERVER SPAWNED. Sending redirects on port {newPort}.");
            return newPort;
        }

        private void SendRedirect(string playerName, int newPort)
        {
            if (!nameToIp.TryGetValue(playerName, out IPEndPoint playerIp))
            {
                Console.WriteLine($"WARN: nameToIp missing entry for {playerName}; cannot send ServerRedirect.");
                return;
            }

            int clientId = -1;
            foreach (KeyValuePair<int, Client> kv in NetworkService.Connections)
            {
                if (kv.Value.ipEndPoint != null && kv.Value.ipEndPoint.Equals(playerIp))
                {
                    clientId = kv.Key;
                    break;
                }
            }

            Console.WriteLine($"SENDING REDIRECT to {playerName} (clientId={clientId} ip={playerIp}) → {myIp}:{newPort}");
            NetworkService.SendServerRedirect(myIp, newPort, clientId, playerIp);

            nameToIp.Remove(playerName);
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
        private int _trackId;
        private Process _serverProcess;
        private IPAddress _ipAddress;
        public IPEndPoint ep;
        public List<Client> playersInServer = new List<Client>();
        public UdpConnection connection;

        public ServerInfo(DateTime startTime, int port, string serverIp, int trackId, string exePath)
        {
            _startTime = startTime;
            this.port = port;
            serverId = serverCount++;
            _trackId = trackId;
            _serverProcess = new Process();
            _ipAddress = IPAddress.Parse(serverIp);

            string fullPath = Path.GetFullPath(exePath);

            _serverProcess.StartInfo.FileName = fullPath;
            _serverProcess.StartInfo.WorkingDirectory = Path.GetDirectoryName(fullPath);
            _serverProcess.StartInfo.Arguments = $"{port} {trackId}";
            _serverProcess.StartInfo.UseShellExecute = true;
            _serverProcess.StartInfo.WindowStyle = ProcessWindowStyle.Normal;

            try
            {
                _serverProcess.Start();
            }
            catch (Exception e)
            {
                Console.WriteLine($"Failed to start server process: {e.Message}");
                Console.WriteLine($"Attempted full path: {fullPath}");
            }
        }

        public void CloseProcess()
        {
            _serverProcess.Close();
        }

        public void SendToServer(byte[] data)
        {
            connection.Send(data);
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
            return player.name.ToLower() == name.ToLower() || player.name.ToUpper() == name.ToUpper();
        }
    }
}
