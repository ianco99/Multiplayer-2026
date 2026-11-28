using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using NetBanana;
using NetBanana.Matchmaking;
using NetBanana.Transport;

namespace Matchmaker.Servers
{
    internal sealed class RunningMatch : IDisposable
    {
        private readonly int matchID;
        private readonly NetworkAuthorityMode authority;
        private readonly TransportKind transport;
        private readonly int port;
        private readonly List<string> playerNames;
        private readonly string mapID;
        private readonly object logLock;
        private Process process;
        private StreamWriter logWriter;
        private float runningSeconds;
        private bool isClosing;

        public int MatchID => matchID;
        public NetworkAuthorityMode Authority => authority;
        public TransportKind Transport => transport;
        public int Port => port;
        public IReadOnlyList<string> PlayerNames => playerNames;
        public string MapID => mapID;
        public float RunningSeconds => runningSeconds;
        public bool HasExited => process == null || process.HasExited;
        public int ExitCode => process == null ? 0 : process.ExitCode;
        public int ProcessID => process == null ? 0 : process.Id;
        public bool IsClosing => isClosing;

        public RunningMatch(int matchID, NetworkAuthorityMode authority, TransportKind transport, int port, IReadOnlyList<string> playerNames, string mapID)
        {
            this.matchID = matchID;
            this.authority = authority;
            this.transport = transport;
            this.port = port;
            this.playerNames = new List<string>(playerNames);
            this.mapID = mapID;
            logLock = new object();
        }

        public void Launch(string executablePath, string commandLine, bool isWindowShown, string logFilePath)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo(executablePath, commandLine);
            startInfo.WorkingDirectory = Path.GetDirectoryName(executablePath);
            startInfo.UseShellExecute = isWindowShown;

            if (!isWindowShown)
            {
                startInfo.CreateNoWindow = true;
                startInfo.RedirectStandardOutput = true;
                startInfo.RedirectStandardError = true;
                Directory.CreateDirectory(Path.GetDirectoryName(logFilePath));
                logWriter = new StreamWriter(logFilePath, false);
                logWriter.AutoFlush = true;
            }

            process = new Process();
            process.StartInfo = startInfo;

            if (!isWindowShown)
            {
                process.OutputDataReceived += OnServerOutputReceived;
                process.ErrorDataReceived += OnServerOutputReceived;
            }

            process.Start();

            if (isWindowShown)
                return;

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }

        public void Tick(float deltaTime)
        {
            runningSeconds += deltaTime;
        }

        public bool HasPlayer(string playerName)
        {
            for (int i = 0; i < playerNames.Count; i++)
            {
                if (string.Equals(playerNames[i], playerName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        public RunningMatchInfo ToInfo()
        {
            return new RunningMatchInfo(matchID, (int)authority, (int)transport, string.Join(ServerLaunchArguments.PLAYER_NAMES_SEPARATOR.ToString(), playerNames), mapID, (int)runningSeconds);
        }

        public void Close()
        {
            isClosing = true;

            if (!HasExited)
                process.Kill(true);
        }

        private void OnServerOutputReceived(object sender, DataReceivedEventArgs dataReceivedEventArgs)
        {
            if (dataReceivedEventArgs.Data == null)
                return;

            lock (logLock)
            {
                if (logWriter != null)
                    logWriter.WriteLine(dataReceivedEventArgs.Data);
            }
        }

        public void Dispose()
        {
            if (process != null)
                process.Dispose();

            lock (logLock)
            {
                if (logWriter != null)
                    logWriter.Dispose();

                logWriter = null;
            }
        }
    }
}
