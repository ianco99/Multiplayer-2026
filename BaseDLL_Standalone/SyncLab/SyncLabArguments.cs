using System;
using System.Collections.Generic;
using System.IO;

namespace SyncLab
{
    public sealed class SyncLabArguments
    {
        private const string MODE_FLAG = "--mode";
        private const string SUITE_FLAG = "--suite";
        private const string PORT_FLAG = "--port";
        private const string ADDRESS_FLAG = "--address";
        private const string SEED_FLAG = "--seed";
        private const string AUTHORITY_FLAG = "--authority";
        private const string TRANSPORT_FLAG = "--transport";
        private const string DURATION_FLAG = "--duration";
        private const string PLAYERS_FLAG = "--players";
        private const string NAME_FLAG = "--name";
        private const string REPLAY_FLAG = "--replay";
        private const string VIA_MATCHMAKER_FLAG = "--via-matchmaker";
        private const string GAME_TRANSPORT_FLAG = "--game-transport";
        private const string MARKER_FLAG = "--marker";
        private const string RECONNECT_WINDOW_FLAG = "--reconnect-window";
        private const string BLUEPRINTS_FLAG = "--blueprints";

        private const string DEFAULT_MODE = "unit";
        private const string DEFAULT_SUITE = "all";
        private const int DEFAULT_PORT = 15500;
        private const string DEFAULT_ADDRESS = "127.0.0.1";
        private const int DEFAULT_SEED = 1;
        private const string DEFAULT_AUTHORITY = "server";
        private const string DEFAULT_TRANSPORT = "udp";
        private const float DEFAULT_DURATION = 20f;
        private const int DEFAULT_PLAYERS = 1;
        private const string DEFAULT_NAME = "LabPlayer";
        private const string DEFAULT_REPLAY_FILE_NAME = "synclab_last.nbreplay";
        private const string DEFAULT_BLUEPRINTS_FOLDER_NAME = "Blueprints";

        private readonly string mode;
        private readonly string suite;
        private readonly int port;
        private readonly string address;
        private readonly int seed;
        private readonly string authority;
        private readonly string transport;
        private readonly float duration;
        private readonly int players;
        private readonly string name;
        private readonly string replayFilePath;
        private readonly bool isViaMatchmaker;
        private readonly string gameTransport;
        private readonly string markerPath;
        private readonly float reconnectWindowSeconds;
        private readonly string blueprintsFolder;

        public string Mode => mode;
        public string Suite => suite;
        public int Port => port;
        public string Address => address;
        public int Seed => seed;
        public string Authority => authority;
        public string Transport => transport;
        public float Duration => duration;
        public int Players => players;
        public string Name => name;
        public string ReplayFilePath => replayFilePath;
        public bool IsViaMatchmaker => isViaMatchmaker;
        public string GameTransport => gameTransport;
        public string MarkerPath => markerPath;
        public float ReconnectWindowSeconds => reconnectWindowSeconds;
        public string BlueprintsFolder => blueprintsFolder;

        public SyncLabArguments(string[] arguments)
        {
            Dictionary<string, string> valueByFlag = new Dictionary<string, string>();

            for (int i = 0; i + 1 < arguments.Length; i += 2)
            {
                valueByFlag[arguments[i]] = arguments[i + 1];
            }

            mode = ReadString(valueByFlag, MODE_FLAG, DEFAULT_MODE);
            suite = ReadString(valueByFlag, SUITE_FLAG, DEFAULT_SUITE);
            port = ReadInt(valueByFlag, PORT_FLAG, DEFAULT_PORT);
            address = ReadString(valueByFlag, ADDRESS_FLAG, DEFAULT_ADDRESS);
            seed = ReadInt(valueByFlag, SEED_FLAG, DEFAULT_SEED);
            authority = ReadString(valueByFlag, AUTHORITY_FLAG, DEFAULT_AUTHORITY);
            transport = ReadString(valueByFlag, TRANSPORT_FLAG, DEFAULT_TRANSPORT);
            duration = ReadFloat(valueByFlag, DURATION_FLAG, DEFAULT_DURATION);
            players = ReadInt(valueByFlag, PLAYERS_FLAG, DEFAULT_PLAYERS);
            name = ReadString(valueByFlag, NAME_FLAG, DEFAULT_NAME);
            replayFilePath = ReadString(valueByFlag, REPLAY_FLAG, Path.Combine(Path.GetTempPath(), DEFAULT_REPLAY_FILE_NAME));
            isViaMatchmaker = ReadString(valueByFlag, VIA_MATCHMAKER_FLAG, bool.FalseString).Equals(bool.TrueString, StringComparison.OrdinalIgnoreCase);
            gameTransport = ReadString(valueByFlag, GAME_TRANSPORT_FLAG, DEFAULT_TRANSPORT);
            markerPath = ReadString(valueByFlag, MARKER_FLAG, string.Empty);
            reconnectWindowSeconds = ReadFloat(valueByFlag, RECONNECT_WINDOW_FLAG, 0f);
            blueprintsFolder = ReadString(valueByFlag, BLUEPRINTS_FLAG, Path.Combine(AppContext.BaseDirectory, DEFAULT_BLUEPRINTS_FOLDER_NAME));
        }

        private static string ReadString(Dictionary<string, string> valueByFlag, string flag, string defaultValue)
        {
            return valueByFlag.TryGetValue(flag, out string value) ? value : defaultValue;
        }

        private static int ReadInt(Dictionary<string, string> valueByFlag, string flag, int defaultValue)
        {
            return valueByFlag.TryGetValue(flag, out string value) ? int.Parse(value) : defaultValue;
        }

        private static float ReadFloat(Dictionary<string, string> valueByFlag, string flag, float defaultValue)
        {
            return valueByFlag.TryGetValue(flag, out string value) ? float.Parse(value, System.Globalization.CultureInfo.InvariantCulture) : defaultValue;
        }
    }
}
