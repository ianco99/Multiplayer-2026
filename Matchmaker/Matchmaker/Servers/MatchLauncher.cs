using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using ianco99.ToolBox.Blueprints;
using ianco99.ToolBox.Services;
using Matchmaker.Tables;
using NetBanana;
using NetBanana.Logs;
using NetBanana.Matchmaking;
using NetBanana.Transport;

namespace Matchmaker.Servers
{
    internal sealed class MatchLauncher : IService, IDisposable
    {
        private const int PORTS_PER_SERVER = 2;
        private const int FIRST_MATCH_ID = 1;
        private const string LOG_FILE_FORMAT = "match_{0}_{1}.log";
        private const string LOG_DATE_FORMAT = "yyyyMMdd_HHmmss";

        public bool IsPersistance => false;

        private ServerCatalog ServerCatalog => ServiceProvider.Instance.GetService<ServerCatalog>();
        private BlueprintBinder BlueprintBinder => ServiceProvider.Instance.GetService<BlueprintBinder>();

        private readonly string dataFolder;
        private readonly string logsFolder;
        private readonly List<RunningMatch> runningMatches;
        private readonly List<RunningMatch> finishedMatches;
        private MatchmakerSettings settings;
        private int nextMatchID;
        private string databasePath;

        public MatchmakerSettings Settings => settings;
        public IReadOnlyList<RunningMatch> RunningMatches => runningMatches;

        public MatchLauncher(string dataFolder, string logsFolder)
        {
            this.dataFolder = dataFolder;
            this.logsFolder = logsFolder;
            runningMatches = new List<RunningMatch>();
            finishedMatches = new List<RunningMatch>();
            nextMatchID = FIRST_MATCH_ID;
            databasePath = string.Empty;
        }

        public void Init()
        {
            object boundSettings = new MatchmakerSettings();
            BlueprintBinder.Apply(ref boundSettings, TableNames.MATCHMAKER_TABLE_NAME, TableNames.DEFAULT_SETTINGS_ID);
            settings = (MatchmakerSettings)boundSettings;
        }

        public void UseDatabase(string databasePath)
        {
            this.databasePath = databasePath;
        }

        public void Tick(float deltaTime)
        {
            finishedMatches.Clear();

            for (int i = 0; i < runningMatches.Count; i++)
            {
                RunningMatch match = runningMatches[i];
                match.Tick(deltaTime);

                if (match.HasExited)
                {
                    finishedMatches.Add(match);
                    continue;
                }

                if (settings.maxMatchSeconds > 0f && match.RunningSeconds > settings.maxMatchSeconds)
                {
                    NetBananaConsole.Warning($"Match {match.MatchID} ran longer than {settings.maxMatchSeconds} s, closing its server");
                    match.Close();
                }
            }

            for (int i = 0; i < finishedMatches.Count; i++)
            {
                RunningMatch match = finishedMatches[i];
                string closeCause = match.IsClosing ? "closed by the matchmaker" : $"exited with code {match.ExitCode}";
                NetBananaConsole.Log($"Match {match.MatchID} ({match.Authority} over {match.Transport}, port {match.Port}) {closeCause} after {match.RunningSeconds:0} s");
                runningMatches.Remove(match);
                match.Dispose();
            }
        }

        public bool TryLaunch(NetworkAuthorityMode authority, TransportKind transport, IReadOnlyList<string> playerNames, out RunningMatch match)
        {
            match = null;

            if (!ServerCatalog.TryGetServer(authority, transport, out ServerData server))
            {
                NetBananaConsole.Error($"No server is configured for {authority} over {transport}");
                return false;
            }

            string executablePath = ServerCatalog.ExecutablePathOf(server);

            if (!File.Exists(executablePath))
            {
                NetBananaConsole.Error($"Server executable not found: {executablePath}");
                return false;
            }

            if (!TryTakeFreePort(out int port))
            {
                NetBananaConsole.Error($"No free port between {settings.serverPortStart} and {settings.serverPortStart + settings.serverPortCount}");
                return false;
            }

            int matchID = nextMatchID;
            nextMatchID++;

            ServerLaunchArguments launchArguments = new ServerLaunchArguments(port, transport, authority, matchID, playerNames, settings.mapID, dataFolder,
                settings.reconnectWindowSeconds, settings.matchEndGraceSeconds, settings.playerWaitTimeoutSeconds, databasePath);
            string commandLine = string.IsNullOrWhiteSpace(server.extraArguments)
                ? launchArguments.ToCommandLine()
                : server.extraArguments + " " + launchArguments.ToCommandLine();
            string logFilePath = Path.Combine(logsFolder, string.Format(LOG_FILE_FORMAT, matchID, DateTime.Now.ToString(LOG_DATE_FORMAT)));

            match = new RunningMatch(matchID, authority, transport, port, playerNames, settings.mapID);
            match.Launch(executablePath, commandLine, server.isWindowShown, logFilePath);
            runningMatches.Add(match);

            string logDestination = server.isWindowShown ? "its own window" : logFilePath;
            NetBananaConsole.Log($"Match {matchID}: launched {Path.GetFileName(executablePath)} (pid {match.ProcessID}) on port {port} for {launchArguments.PlayerNamesText}, log in {logDestination}");
            return true;
        }

        public bool TryGetMatch(int matchID, out RunningMatch match)
        {
            for (int i = 0; i < runningMatches.Count; i++)
            {
                if (runningMatches[i].MatchID == matchID && !runningMatches[i].IsClosing)
                {
                    match = runningMatches[i];
                    return true;
                }
            }

            match = null;
            return false;
        }

        public bool TryFindMatchOfPlayer(string playerName, out RunningMatch match)
        {
            for (int i = 0; i < runningMatches.Count; i++)
            {
                if (runningMatches[i].HasPlayer(playerName) && !runningMatches[i].IsClosing)
                {
                    match = runningMatches[i];
                    return true;
                }
            }

            match = null;
            return false;
        }

        public void CollectRunningMatches(NetworkAuthorityMode authority, List<RunningMatchInfo> matchInfos)
        {
            matchInfos.Clear();

            for (int i = 0; i < runningMatches.Count; i++)
            {
                if (runningMatches[i].Authority == authority && !runningMatches[i].IsClosing)
                    matchInfos.Add(runningMatches[i].ToInfo());
            }
        }

        public bool Close(int matchID, string reason)
        {
            if (!TryGetMatch(matchID, out RunningMatch match))
                return false;

            NetBananaConsole.Log($"Closing match {matchID}: {reason}");
            match.Close();
            return true;
        }

        public void CloseAll(string reason)
        {
            for (int i = 0; i < runningMatches.Count; i++)
            {
                if (runningMatches[i].HasExited)
                    continue;

                NetBananaConsole.Log($"Closing match {runningMatches[i].MatchID}: {reason}");
                runningMatches[i].Close();
            }
        }

        private bool TryTakeFreePort(out int port)
        {
            IPGlobalProperties globalProperties = IPGlobalProperties.GetIPGlobalProperties();
            IPEndPoint[] udpListeners = globalProperties.GetActiveUdpListeners();
            IPEndPoint[] tcpListeners = globalProperties.GetActiveTcpListeners();
            int lastPort = settings.serverPortStart + settings.serverPortCount;

            for (int candidate = settings.serverPortStart; candidate + PORTS_PER_SERVER <= lastPort; candidate += PORTS_PER_SERVER)
            {
                if (IsPortRangeTaken(candidate, udpListeners) || IsPortRangeTaken(candidate, tcpListeners) || IsUsedByRunningMatch(candidate))
                    continue;

                port = candidate;
                return true;
            }

            port = 0;
            return false;
        }

        private static bool IsPortRangeTaken(int firstPort, IPEndPoint[] listeners)
        {
            for (int i = 0; i < listeners.Length; i++)
            {
                if (listeners[i].Port >= firstPort && listeners[i].Port < firstPort + PORTS_PER_SERVER)
                    return true;
            }

            return false;
        }

        private bool IsUsedByRunningMatch(int firstPort)
        {
            for (int i = 0; i < runningMatches.Count; i++)
            {
                if (runningMatches[i].Port == firstPort)
                    return true;
            }

            return false;
        }

        public void Dispose()
        {
            CloseAll("matchmaker shutting down");

            for (int i = 0; i < runningMatches.Count; i++)
            {
                runningMatches[i].Dispose();
            }

            runningMatches.Clear();
        }
    }
}
