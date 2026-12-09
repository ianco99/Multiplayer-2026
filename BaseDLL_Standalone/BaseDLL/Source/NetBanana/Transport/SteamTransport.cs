using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Steamworks;

namespace NetBanana.Transport
{
    [Transport(TransportKind.Steam)]
    internal sealed class SteamTransport : ITransport
    {
        private const int SERVER_CONNECTION_ID = 0;
        private const int MAX_MESSAGES_PER_POLL = 256;
        private const int ALLOW_WITHOUT_AUTHENTICATION = 2;
        private const int QUERY_PORT_OFFSET = 1;
        private const int ANY_IPV4_ADDRESS = 0;
        private const float MILLISECONDS_PER_SECOND = 1000f;
        private const int APPLICATION_CLOSE_REASON = (int)ESteamNetConnectionEnd.k_ESteamNetConnectionEnd_App_Min;
        private const string SERVER_VERSION = "1.0.0.0";
        private const string CLOSE_DEBUG_TEXT = "Closed by NetBanana";

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        private readonly Dictionary<uint, int> connectionIDByHandle;
        private readonly Dictionary<int, HSteamNetConnection> handleByConnectionID;
        private readonly List<TransportEvent> pendingEvents;
        private readonly IntPtr[] receivedMessages;
        private Callback<SteamNetConnectionStatusChangedCallback_t> connectionStatusChangedCallback;
        private HSteamListenSocket listenSocket;
        private HSteamNetPollGroup pollGroup;
        private HSteamNetConnection serverConnection;
        private bool isServer;
        private bool isStarted;
        private int nextConnectionID;

        public TransportKind Kind => TransportKind.Steam;
        public bool RequiresIntegrityCheck => true;

        public SteamTransport()
        {
            connectionIDByHandle = new Dictionary<uint, int>();
            handleByConnectionID = new Dictionary<int, HSteamNetConnection>();
            pendingEvents = new List<TransportEvent>();
            receivedMessages = new IntPtr[MAX_MESSAGES_PER_POLL];
            listenSocket = HSteamListenSocket.Invalid;
            pollGroup = HSteamNetPollGroup.Invalid;
            serverConnection = HSteamNetConnection.Invalid;
        }

        public void StartServer(int port)
        {
            isServer = true;
            nextConnectionID = SERVER_CONNECTION_ID + 1;

            if (!GameServer.Init(ANY_IPV4_ADDRESS, (ushort)port, (ushort)(port + QUERY_PORT_OFFSET), EServerMode.eServerModeNoAuthentication, SERVER_VERSION))
                throw new SteamTransportException($"Steam game server could not start on port {port} (query port {port + QUERY_PORT_OFFSET}). " +
                                                  "Check that steam_api64.dll and steam_appid.txt are next to the executable and the ports are free.");

            SteamGameServer.SetDedicatedServer(true);
            SteamGameServer.LogOnAnonymous();
            connectionStatusChangedCallback = Callback<SteamNetConnectionStatusChangedCallback_t>.CreateGameServer(OnConnectionStatusChanged);

            SteamNetworkingIPAddr localAddress = new SteamNetworkingIPAddr();
            localAddress.Clear();
            localAddress.SetIPv4(ANY_IPV4_ADDRESS, (ushort)port);
            SteamNetworkingConfigValue_t[] options = CreateConnectionOptions();
            listenSocket = SteamGameServerNetworkingSockets.CreateListenSocketIP(ref localAddress, options.Length, options);
            pollGroup = SteamGameServerNetworkingSockets.CreatePollGroup();

            if (listenSocket == HSteamListenSocket.Invalid)
                throw new SteamTransportException($"Steam could not open a listen socket on port {port}");

            isStarted = true;
            NetBananaConsole.Log($"Steam game server listening on port {port}");
        }

        public void Connect(string address, int port)
        {
            isServer = false;

            if (!SteamAPI.Init())
            {
                NetBananaConsole.Error("Steam is not available: start the Steam client, log in, and keep steam_appid.txt next to the game");
                pendingEvents.Add(new TransportEvent(TransportEventKind.Disconnected, SERVER_CONNECTION_ID, null));
                return;
            }

            connectionStatusChangedCallback = Callback<SteamNetConnectionStatusChangedCallback_t>.Create(OnConnectionStatusChanged);

            SteamNetworkingIPAddr serverAddress = new SteamNetworkingIPAddr();
            serverAddress.Clear();

            if (!serverAddress.ParseString($"{ResolveIPv4(address)}:{port}"))
            {
                FailConnect($"'{address}:{port}' is not a valid address for a Steam connection");
                return;
            }

            SteamNetworkingConfigValue_t[] options = CreateConnectionOptions();
            serverConnection = SteamNetworkingSockets.ConnectByIPAddress(ref serverAddress, options.Length, options);

            if (serverConnection == HSteamNetConnection.Invalid)
            {
                FailConnect($"Steam could not start a connection to {address}:{port}");
                return;
            }

            connectionIDByHandle[serverConnection.m_HSteamNetConnection] = SERVER_CONNECTION_ID;
            handleByConnectionID[SERVER_CONNECTION_ID] = serverConnection;
            isStarted = true;
            NetBananaConsole.Log($"Connecting to {address}:{port} through Steam");
        }

        public void Send(int connectionID, byte[] data)
        {
            if (!isStarted || !handleByConnectionID.TryGetValue(connectionID, out HSteamNetConnection connection))
                return;

            GCHandle pinnedData = GCHandle.Alloc(data, GCHandleType.Pinned);

            try
            {
                IntPtr dataPointer = pinnedData.AddrOfPinnedObject();

                if (isServer)
                    SteamGameServerNetworkingSockets.SendMessageToConnection(connection, dataPointer, (uint)data.Length, Constants.k_nSteamNetworkingSend_UnreliableNoNagle, out long serverMessageNumber);
                else
                    SteamNetworkingSockets.SendMessageToConnection(connection, dataPointer, (uint)data.Length, Constants.k_nSteamNetworkingSend_UnreliableNoNagle, out long clientMessageNumber);
            }
            finally
            {
                pinnedData.Free();
            }
        }

        public void Disconnect(int connectionID)
        {
            if (!handleByConnectionID.TryGetValue(connectionID, out HSteamNetConnection connection))
                return;

            CloseSteamConnection(connection);
            Forget(connection);
            pendingEvents.Add(new TransportEvent(TransportEventKind.Disconnected, connectionID, null));
        }

        public void Poll(List<TransportEvent> receivedEvents)
        {
            if (isStarted)
            {
                if (isServer)
                    GameServer.RunCallbacks();
                else
                    SteamAPI.RunCallbacks();
            }

            for (int i = 0; i < pendingEvents.Count; i++)
            {
                receivedEvents.Add(pendingEvents[i]);
            }

            pendingEvents.Clear();

            if (!isStarted)
                return;

            TakeMessages(ReceiveMessages(), receivedEvents);
        }

        public void Close()
        {
            if (!isStarted)
                return;

            List<HSteamNetConnection> openConnections = new List<HSteamNetConnection>(handleByConnectionID.Values);

            for (int i = 0; i < openConnections.Count; i++)
            {
                CloseSteamConnection(openConnections[i]);
            }

            connectionIDByHandle.Clear();
            handleByConnectionID.Clear();

            if (isServer)
            {
                SteamGameServerNetworkingSockets.CloseListenSocket(listenSocket);
                SteamGameServerNetworkingSockets.DestroyPollGroup(pollGroup);
                GameServer.Shutdown();
            }
            else
            {
                SteamAPI.Shutdown();
            }

            if (connectionStatusChangedCallback != null)
                connectionStatusChangedCallback.Dispose();

            connectionStatusChangedCallback = null;
            isStarted = false;
        }

        private void OnConnectionStatusChanged(SteamNetConnectionStatusChangedCallback_t statusChanged)
        {
            HSteamNetConnection connection = statusChanged.m_hConn;
            ESteamNetworkingConnectionState state = statusChanged.m_info.m_eState;

            if (state == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting)
            {
                if (isServer && statusChanged.m_info.m_hListenSocket != HSteamListenSocket.Invalid)
                    AcceptIncoming(connection);

                return;
            }

            if (state == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected)
            {
                if (connectionIDByHandle.TryGetValue(connection.m_HSteamNetConnection, out int connectedID))
                    pendingEvents.Add(new TransportEvent(TransportEventKind.Connected, connectedID, null));

                return;
            }

            bool isClosed = state == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer ||
                            state == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally;

            if (!isClosed)
                return;

            if (!connectionIDByHandle.TryGetValue(connection.m_HSteamNetConnection, out int closedID))
            {
                CloseSteamConnection(connection);
                return;
            }

            TakeLastMessages(connection);
            CloseSteamConnection(connection);
            NetBananaConsole.Warning($"Steam connection {closedID} closed ({state}, end reason {statusChanged.m_info.m_eEndReason})");
            Forget(connection);
            pendingEvents.Add(new TransportEvent(TransportEventKind.Disconnected, closedID, null));
        }

        private void FailConnect(string error)
        {
            NetBananaConsole.Error(error);
            SteamAPI.Shutdown();
            connectionStatusChangedCallback.Dispose();
            connectionStatusChangedCallback = null;
            pendingEvents.Add(new TransportEvent(TransportEventKind.Disconnected, SERVER_CONNECTION_ID, null));
        }

        private void AcceptIncoming(HSteamNetConnection connection)
        {
            if (SteamGameServerNetworkingSockets.AcceptConnection(connection) != EResult.k_EResultOK)
            {
                CloseSteamConnection(connection);
                return;
            }

            SteamGameServerNetworkingSockets.SetConnectionPollGroup(connection, pollGroup);
            int connectionID = nextConnectionID;
            nextConnectionID++;
            connectionIDByHandle[connection.m_HSteamNetConnection] = connectionID;
            handleByConnectionID[connectionID] = connection;
        }

        private int ReceiveMessages()
        {
            if (isServer)
                return SteamGameServerNetworkingSockets.ReceiveMessagesOnPollGroup(pollGroup, receivedMessages, MAX_MESSAGES_PER_POLL);

            if (serverConnection == HSteamNetConnection.Invalid)
                return 0;

            return SteamNetworkingSockets.ReceiveMessagesOnConnection(serverConnection, receivedMessages, MAX_MESSAGES_PER_POLL);
        }

        private void TakeLastMessages(HSteamNetConnection connection)
        {
            int messageCount;

            do
            {
                messageCount = isServer
                    ? SteamGameServerNetworkingSockets.ReceiveMessagesOnConnection(connection, receivedMessages, MAX_MESSAGES_PER_POLL)
                    : SteamNetworkingSockets.ReceiveMessagesOnConnection(connection, receivedMessages, MAX_MESSAGES_PER_POLL);
                TakeMessages(messageCount, pendingEvents);
            }
            while (messageCount == MAX_MESSAGES_PER_POLL);
        }

        private void TakeMessages(int messageCount, List<TransportEvent> takenEvents)
        {
            for (int i = 0; i < messageCount; i++)
            {
                SteamNetworkingMessage_t message = SteamNetworkingMessage_t.FromIntPtr(receivedMessages[i]);
                byte[] data = new byte[message.m_cbSize];
                Marshal.Copy(message.m_pData, data, 0, message.m_cbSize);
                SteamNetworkingMessage_t.Release(receivedMessages[i]);

                if (connectionIDByHandle.TryGetValue(message.m_conn.m_HSteamNetConnection, out int connectionID))
                    takenEvents.Add(new TransportEvent(TransportEventKind.Data, connectionID, data));
            }
        }

        private void CloseSteamConnection(HSteamNetConnection connection)
        {
            if (isServer)
                SteamGameServerNetworkingSockets.CloseConnection(connection, APPLICATION_CLOSE_REASON, CLOSE_DEBUG_TEXT, false);
            else
                SteamNetworkingSockets.CloseConnection(connection, APPLICATION_CLOSE_REASON, CLOSE_DEBUG_TEXT, false);
        }

        private void Forget(HSteamNetConnection connection)
        {
            if (!connectionIDByHandle.TryGetValue(connection.m_HSteamNetConnection, out int connectionID))
                return;

            connectionIDByHandle.Remove(connection.m_HSteamNetConnection);
            handleByConnectionID.Remove(connectionID);

            if (connection == serverConnection)
                serverConnection = HSteamNetConnection.Invalid;
        }

        private SteamNetworkingConfigValue_t[] CreateConnectionOptions()
        {
            int connectTimeoutMilliseconds = (int)(NetworkService.Settings.ServerConnectRetrySeconds * MILLISECONDS_PER_SECOND);

            return new SteamNetworkingConfigValue_t[]
            {
                CreateOption(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_IP_AllowWithoutAuth, ALLOW_WITHOUT_AUTHENTICATION),
                CreateOption(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_TimeoutInitial, connectTimeoutMilliseconds),
            };
        }

        private static SteamNetworkingConfigValue_t CreateOption(ESteamNetworkingConfigValue configValue, int value)
        {
            SteamNetworkingConfigValue_t option = new SteamNetworkingConfigValue_t();
            option.m_eValue = configValue;
            option.m_eDataType = ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32;
            option.m_val.m_int32 = value;
            return option;
        }

        private static string ResolveIPv4(string address)
        {
            if (IPAddress.TryParse(address, out IPAddress parsedAddress))
                return parsedAddress.ToString();

            IPAddress[] resolvedAddresses = Dns.GetHostAddresses(address);

            for (int i = 0; i < resolvedAddresses.Length; i++)
            {
                if (resolvedAddresses[i].AddressFamily == AddressFamily.InterNetwork)
                    return resolvedAddresses[i].ToString();
            }

            return address;
        }
    }
}
