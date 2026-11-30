using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Authority;
using NetBanana.Connections;
using NetBanana.Disconnects;
using NetBanana.Disconnects.Events;
using NetBanana.Factory;
using NetBanana.Handshake;
using NetBanana.Matchmaking;
using NetBanana.Ping.Events;
using NetBanana.Session;
using NetBanana.Transport;
using Shooter.Architecture.Data;
using Shooter.Architecture.Gameplay;
using Shooter.Architecture.Models;

namespace SyncLab.Network
{
    public sealed class LabGameplayRunner
    {
        private const string RULES_SUITE = "rules";
        private const string OPPONENT_SUITE = "opponent";
        private const string DROP_SUITE = "drop";
        private const string DROP_PLAIN_SUITE = "drop-plain";
        private const string HOLD_SUITE = "hold";
        private const string HOLD_BUFFED_SUITE = "hold-buffed";
        private const string HOLD_STALL_SUITE = "hold-stall";
        private const string RETURN_SUITE = "return";
        private const string RETURN_QUIT_SUITE = "return-quit";
        private const string RETURN_CRASH_SUITE = "return-crash";
        private const string SPECTATE_SUITE = "spectate";
        private const string STALL_SUITE = "stall";
        private const string NO_MATCHMAKER_SUITE = "no-matchmaker";
        private const string CANCEL_CONNECT_SUITE = "cancel-connect";
        private const string EXPIRE_SUITE = "expire";
        private const string SPAWN_SUITE = "spawn";
        private const string QUIT_SUITE = "quit";
        private const string BANNED_SUITE = "banned";
        private const string REMAIN_SUITE = "remain";
        private const string SURVIVE_SUITE = "survive";
        private const string BANNED_TERM = "badword";

        private const string MAP_ID = "Arena";
        private const string PAUSED_MARKER_SUFFIX = ".paused";
        private const string JOINING_MARKER_SUFFIX = ".joining";

        private const int PISTOL_INDEX = 0;
        private const int RIFLE_INDEX = 1;
        private const int PLAYERS_PER_MATCH = 2;
        private const int SHOTS_BEFORE_DROP = 3;
        private const int STALL_MILLISECONDS = 1500;
        private const int JOIN_DELAY_MILLISECONDS = 400;
        private const float POWER_UP_X = 5f;
        private const float POWER_UP_Z = 5f;
        private const float AWAY_X = -20f;
        private const float AWAY_Z = -20f;
        private const float STEP_TIMEOUT_SECONDS = 15f;
        private const float MATCH_TIMEOUT_SECONDS = 180f;
        private const float CADENCE_TEST_SECONDS = 3.2f;
        private const float TIME_TOLERANCE = 0.02f;
        private const float BUFF_TOLERANCE = 0.75f;
        private const float RESPAWN_TOLERANCE = 1.5f;
        private const float EXPECTED_MULTIPLIER = 1.5f;
        private const float SETTLE_SECONDS = 1.5f;
        private const float PAUSE_OBSERVE_SECONDS = 4f;
        private const float NO_MULTIPLIER = 1f;
        private const float CONNECT_REPORT_SECONDS = 6f;
        private const float CONNECT_WATCH_SECONDS = 40f;
        private const float LONGEST_FRAME_SECONDS = 0.25f;
        private const float CANCEL_AFTER_SECONDS = 1f;
        private const float AFTER_CANCEL_SECONDS = 3f;

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
        private NetworkAuthority NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthority>();
        private PlayerRoster PlayerRoster => ServiceProvider.Instance.GetService<PlayerRoster>();
        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private readonly SyncLabArguments arguments;
        private readonly SyncLabReport report;
        private readonly List<PlayerModel> players;
        private readonly List<PlayerInputModel> inputs;
        private LabGameplayNode node;
        private PlayerModel me;
        private PlayerModel opponent;
        private PlayerInputModel input;
        private PowerUpModel powerUp;
        private int abruptDisconnectCount;
        private bool isConnectionLost;
        private bool wasDisconnectedByServer;
        private DisconnectReason serverDisconnectReason;

        public LabGameplayRunner(SyncLabArguments arguments, SyncLabReport report)
        {
            this.arguments = arguments;
            this.report = report;
            players = new List<PlayerModel>();
            inputs = new List<PlayerInputModel>();
        }

        public void Run()
        {
            using (node = new LabGameplayNode($"[{arguments.Name}]", arguments.BlueprintsFolder, POWER_UP_X, POWER_UP_Z))
            {
                EventBus.Subscribe<RemotePeerTimedOutEvent>(OnRemotePeerTimedOut);
                EventBus.Subscribe<ConnectionLostEvent>(OnConnectionLost);
                EventBus.Subscribe<DisconnectedByServerEvent>(OnDisconnectedByServer);
                AnnounceJoin();
                node.Connect(CreateStartSettings(), MAP_ID);

                RunSuite();
                EventBus.UnSubscribe<RemotePeerTimedOutEvent>(OnRemotePeerTimedOut);
                EventBus.UnSubscribe<ConnectionLostEvent>(OnConnectionLost);
                EventBus.UnSubscribe<DisconnectedByServerEvent>(OnDisconnectedByServer);
            }
        }

        private NetworkStartSettings CreateStartSettings()
        {
            NetworkAuthorityMode authority = ServerLaunchArguments.ParseAuthority(arguments.Authority);
            TransportKind transport = ServerLaunchArguments.ParseTransport(arguments.Transport);

            if (arguments.Suite == NO_MATCHMAKER_SUITE || arguments.Suite == CANCEL_CONNECT_SUITE)
                return NetworkStartSettings.ForMatchmaker(transport, arguments.Address, arguments.Port, arguments.Name, authority, TransportKind.Udp, HandshakePurpose.Play);

            return NetworkStartSettings.ForGameServer(transport, arguments.Address, arguments.Port, arguments.Name, authority, PurposeOfSuite(), 0);
        }

        private HandshakePurpose PurposeOfSuite()
        {
            if (arguments.Suite == RETURN_SUITE || arguments.Suite == RETURN_QUIT_SUITE || arguments.Suite == RETURN_CRASH_SUITE)
                return HandshakePurpose.Reconnect;

            return arguments.Suite == SPECTATE_SUITE ? HandshakePurpose.Spectate : HandshakePurpose.Play;
        }

        private void AnnounceJoin()
        {
            if (arguments.Suite != SPECTATE_SUITE && arguments.Suite != RETURN_QUIT_SUITE && arguments.Suite != RETURN_CRASH_SUITE)
                return;

            CreateMarker(JOINING_MARKER_SUFFIX);
            node.Stall(JOIN_DELAY_MILLISECONDS);
        }

        private void RunSuite()
        {
            if (arguments.Suite == RULES_SUITE)
                RunRules();
            else if (arguments.Suite == OPPONENT_SUITE)
                RunOpponent();
            else if (arguments.Suite == DROP_SUITE)
                RunDrop(true);
            else if (arguments.Suite == DROP_PLAIN_SUITE)
                RunDrop(false);
            else if (arguments.Suite == HOLD_SUITE)
                RunHold();
            else if (arguments.Suite == HOLD_BUFFED_SUITE)
                RunHoldBuffed();
            else if (arguments.Suite == HOLD_STALL_SUITE)
                RunHoldStall();
            else if (arguments.Suite == RETURN_SUITE)
                RunReturn();
            else if (arguments.Suite == RETURN_QUIT_SUITE || arguments.Suite == RETURN_CRASH_SUITE)
                RunInterruptedReturn();
            else if (arguments.Suite == SPECTATE_SUITE)
                RunSpectate();
            else if (arguments.Suite == STALL_SUITE)
                RunStall();
            else if (arguments.Suite == NO_MATCHMAKER_SUITE)
                RunNoMatchmaker();
            else if (arguments.Suite == CANCEL_CONNECT_SUITE)
                RunCancelConnect();
            else if (arguments.Suite == EXPIRE_SUITE)
                RunExpire();
            else if (arguments.Suite == SPAWN_SUITE)
                RunSpawn();
            else if (arguments.Suite == QUIT_SUITE)
                RunQuit();
            else if (arguments.Suite == BANNED_SUITE)
                RunBanned();
            else if (arguments.Suite == REMAIN_SUITE)
                RunRemain();
            else if (arguments.Suite == SURVIVE_SUITE)
                RunSurvive();
            else
                report.Check(arguments.Suite, "known gameplay suite", false, arguments.Suite);
        }

        private void RunRules()
        {
            if (!WaitForMatch())
                return;

            node.MoveTo(AWAY_X, AWAY_Z);
            CheckSameWeaponCadence();
            CheckSwapCadence();
            CheckReloadAndSwitchRules();
            CheckQuickClick();
            CheckPowerUp();
            CheckKill();
        }

        private void CheckSameWeaponCadence()
        {
            node.ClearShots();
            float elapsed = 0f;
            input.SetFireHeld(true);

            while (elapsed < CADENCE_TEST_SECONDS)
            {
                input.RequestWeapon(PISTOL_INDEX);
                elapsed += node.Step();
            }

            input.SetFireHeld(false);
            float cadence = GameTables.WeaponAt(PISTOL_INDEX).cadence;
            float shortestInterval = ShortestInterval(node.PistolShotTimes);
            report.Check(arguments.Suite, "tapping the held weapon never beats the pistol cadence",
                node.PistolShotTimes.Count > 1 && shortestInterval >= cadence - TIME_TOLERANCE,
                $"{node.PistolShotTimes.Count} shots, shortest interval {shortestInterval:0.000} s, cadence {cadence} s");
        }

        private void CheckSwapCadence()
        {
            WaitUntil(() => false, GameTables.WeaponAt(RIFLE_INDEX).cadence);
            node.ClearShots();
            float elapsed = 0f;
            bool isRifleNext = true;
            input.SetFireHeld(true);

            while (elapsed < CADENCE_TEST_SECONDS)
            {
                input.RequestWeapon(isRifleNext ? RIFLE_INDEX : PISTOL_INDEX);
                isRifleNext = !isRifleNext;
                elapsed += node.Step();
            }

            input.SetFireHeld(false);
            float cadence = GameTables.WeaponAt(RIFLE_INDEX).cadence;
            float shortestInterval = ShortestInterval(node.RifleShotTimes);
            report.Check(arguments.Suite, "swapping weapons never beats the rifle cadence",
                node.RifleShotTimes.Count > 1 && shortestInterval >= cadence - TIME_TOLERANCE,
                $"{node.RifleShotTimes.Count} shots, shortest interval {shortestInterval:0.000} s, cadence {cadence} s");
        }

        private void CheckReloadAndSwitchRules()
        {
            input.RequestWeapon(PISTOL_INDEX);
            WaitUntil(() => me.CurrentWeaponIndex == PISTOL_INDEX, SETTLE_SECONDS);
            int ammoBefore = me.WeaponAt(PISTOL_INDEX).ammo;
            input.RequestReload();
            WaitUntil(() => false, TIME_TOLERANCE);
            report.Check(arguments.Suite, "reloading on the ground does nothing", me.WeaponAt(PISTOL_INDEX).ammo == ammoBefore, $"{ammoBefore} -> {me.WeaponAt(PISTOL_INDEX).ammo}");

            node.SetAirborne(true);
            WaitUntil(() => !me.IsGrounded, SETTLE_SECONDS);
            input.RequestReload();
            input.RequestWeapon(RIFLE_INDEX);
            WaitUntil(() => false, TIME_TOLERANCE);
            WeaponState pistol = me.WeaponAt(PISTOL_INDEX);
            report.Check(arguments.Suite, "reloading in the air refills the magazine", pistol.ammo == pistol.magazine, $"{pistol.ammo}/{pistol.magazine}");
            report.Check(arguments.Suite, "switching in the air does nothing", me.CurrentWeaponIndex == PISTOL_INDEX, $"weapon {me.CurrentWeaponIndex}");
            node.SetAirborne(false);
            WaitUntil(() => me.IsGrounded, SETTLE_SECONDS);
        }

        private void CheckQuickClick()
        {
            float cadence = GameTables.WeaponAt(PISTOL_INDEX).cadence;
            WaitUntil(() => false, cadence);
            node.ClearShots();
            input.SetFireHeld(true);
            input.RequestFire();
            input.SetFireHeld(false);
            WaitUntil(() => false, cadence + cadence);
            report.Check(arguments.Suite, "a click shorter than a tick fires exactly once", node.PistolShotTimes.Count == 1, $"{node.PistolShotTimes.Count} shots");
        }

        private void CheckPowerUp()
        {
            WaitUntil(() => TryFindPowerUp() && powerUp.IsActive, STEP_TIMEOUT_SECONDS);
            node.MoveTo(POWER_UP_X, POWER_UP_Z);
            bool hasBuff = WaitUntil(() => me.SpeedMultiplier > NO_MULTIPLIER, STEP_TIMEOUT_SECONDS);
            float buffStart = node.ElapsedSeconds;
            report.Check(arguments.Suite, "the power-up multiplies move and jump speed by 1.5",
                hasBuff && me.SpeedMultiplier == EXPECTED_MULTIPLIER && me.JumpMultiplier == EXPECTED_MULTIPLIER, $"x{me.SpeedMultiplier} / x{me.JumpMultiplier}");

            WaitUntil(() => !powerUp.IsActive, STEP_TIMEOUT_SECONDS);
            float pickupTime = node.ElapsedSeconds;
            node.MoveTo(AWAY_X, AWAY_Z);
            PowerUpData powerUpData = GameTables.PowerUp;
            WaitUntil(() => me.SpeedMultiplier == NO_MULTIPLIER, powerUpData.duration + STEP_TIMEOUT_SECONDS);
            float buffSeconds = node.ElapsedSeconds - buffStart;
            report.Check(arguments.Suite, "the buff lasts 10 s", Math.Abs(buffSeconds - powerUpData.duration) < BUFF_TOLERANCE, $"{buffSeconds:0.00} s");

            WaitUntil(() => powerUp.IsActive, powerUpData.respawnMaxSeconds + STEP_TIMEOUT_SECONDS);
            float respawnSeconds = node.ElapsedSeconds - pickupTime;
            bool isInRange = respawnSeconds > powerUpData.respawnMinSeconds - RESPAWN_TOLERANCE && respawnSeconds < powerUpData.respawnMaxSeconds + RESPAWN_TOLERANCE;
            report.Check(arguments.Suite, "the power-up comes back after 30-45 s", powerUp.IsActive && isInRange, $"{respawnSeconds:0.0} s");
        }

        private void CheckKill()
        {
            node.SetShotsHitting(true);
            input.SetFireHeld(true);

            bool hasEnded = WaitUntil(() =>
            {
                bool isEmpty = me.WeaponAt(me.CurrentWeaponIndex).ammo == 0;
                node.SetAirborne(isEmpty);

                if (isEmpty && !me.IsGrounded)
                    input.RequestReload();

                return NetworkService.Session.HasEnded;
            }, MATCH_TIMEOUT_SECONDS);

            input.SetFireHeld(false);
            report.Check(arguments.Suite, "the first kill ends the match and I win",
                hasEnded && NetworkService.Session.EndReason == ShooterEndReasons.KILL && NetworkService.Session.WinnerClientID == NetworkAuthority.LocalClientID,
                $"phase {NetworkService.Session.Phase}, reason {NetworkService.Session.EndReason}, winner {NetworkService.Session.WinnerClientID}");
        }

        private void RunOpponent()
        {
            if (!WaitForMatch())
                return;

            node.MoveTo(-AWAY_X, AWAY_Z);
            WaitUntil(() => NetworkService.Session.HasEnded || !NetworkService.IsRunning, MATCH_TIMEOUT_SECONDS);
        }

        private void RunDrop(bool isPickingUp)
        {
            if (!WaitForMatch())
                return;

            node.MoveTo(AWAY_X, AWAY_Z);
            WaitUntil(() => TryFindPowerUp() && powerUp.IsActive, STEP_TIMEOUT_SECONDS);

            if (isPickingUp)
            {
                input.SetFireHeld(true);
                WaitUntil(() => node.PistolShotTimes.Count >= SHOTS_BEFORE_DROP, STEP_TIMEOUT_SECONDS);
                input.SetFireHeld(false);
                WaitUntil(() => me.Health < GameTables.Player.health, STEP_TIMEOUT_SECONDS);
                node.MoveTo(POWER_UP_X, POWER_UP_Z);
                WaitUntil(() => me.SpeedMultiplier > NO_MULTIPLIER, STEP_TIMEOUT_SECONDS);
                node.MoveTo(AWAY_X, AWAY_Z);
            }
            else
            {
                WaitUntil(() => opponent.SpeedMultiplier > NO_MULTIPLIER, STEP_TIMEOUT_SECONDS);
            }

            WaitUntil(() => false, SETTLE_SECONDS);
            Console.WriteLine($"[{arguments.Name}] READY hp {me.Health}, ammo {me.WeaponAt(PISTOL_INDEX).ammo}, buff {me.BuffSecondsLeft}, power-up active {powerUp.IsActive}");
            CreateMarker(string.Empty);
            WaitUntil(() => !NetworkService.IsRunning, MATCH_TIMEOUT_SECONDS);
        }

        private void RunHold()
        {
            if (!WaitForMatch())
                return;

            string suite = arguments.Suite;
            node.MoveTo(-AWAY_X, AWAY_Z);
            node.SetShotsHitting(true);
            input.SetFireHeld(true);
            WaitUntil(() => node.PistolShotTimes.Count > 0, STEP_TIMEOUT_SECONDS);
            input.SetFireHeld(false);
            node.SetShotsHitting(false);

            if (!WaitForPauseAndResume())
                return;

            WaitUntil(() => false, SETTLE_SECONDS);
            CheckObjectCounts();
            FindModels();
            int expectedHealth = GameTables.Player.health - GameTables.WeaponAt(PISTOL_INDEX).damage;
            report.Check(suite, "I still see the opponent's damage after the reconnect", opponent.Health == expectedHealth, $"{opponent.Health} HP, expected {expectedHealth}");
            report.Check(suite, "I got the abrupt-disconnect message", abruptDisconnectCount == 1, $"{abruptDisconnectCount} messages");

            bool hasRespawned = WaitUntil(() => TryFindPowerUp() && powerUp.IsActive, GameTables.PowerUp.respawnMaxSeconds + STEP_TIMEOUT_SECONDS);
            report.Check(suite, "the power-up comes back after its host reconnected", hasRespawned, $"active {hasRespawned}");
            NetworkService.Disconnect(DisconnectReason.Quit);
        }

        private void RunHoldBuffed()
        {
            if (!WaitForMatch())
                return;

            string suite = arguments.Suite;
            WaitUntil(() => TryFindPowerUp() && powerUp.IsActive, STEP_TIMEOUT_SECONDS);
            node.MoveTo(POWER_UP_X, POWER_UP_Z);
            bool hasBuff = WaitUntil(() => me.SpeedMultiplier > NO_MULTIPLIER, STEP_TIMEOUT_SECONDS);
            node.MoveTo(-AWAY_X, AWAY_Z);
            report.Check(suite, "I have the buff before the opponent drops", hasBuff, $"x{me.SpeedMultiplier}");

            WaitUntil(() => NetworkService.Session.Phase == SessionPhases.PAUSED, MATCH_TIMEOUT_SECONDS);
            int secondsAtPause = me.BuffSecondsLeft;
            WaitUntil(() => false, PAUSE_OBSERVE_SECONDS);
            int secondsLater = me.BuffSecondsLeft;
            report.Check(suite, "the buff timer is frozen while the match is paused",
                NetworkService.Session.Phase == SessionPhases.PAUSED && secondsAtPause > 0 && secondsAtPause == secondsLater,
                $"{secondsAtPause} s -> {secondsLater} s, phase {NetworkService.Session.Phase}");
            NetworkService.Disconnect(DisconnectReason.Quit);
        }

        private void RunHoldStall()
        {
            if (!WaitForMatch())
                return;

            string suite = arguments.Suite;
            WaitUntil(() => NetworkService.Session.Phase == SessionPhases.PAUSED, MATCH_TIMEOUT_SECONDS);
            int pausedClientID = NetworkService.Session.PausedForClientID;
            WaitUntil(() => abruptDisconnectCount > 0, SETTLE_SECONDS);
            report.Check(suite, "I got the abrupt-disconnect message", abruptDisconnectCount == 1, $"{abruptDisconnectCount} messages");
            CreateMarker(PAUSED_MARKER_SUFFIX);
            WaitUntil(() => HasMarker(JOINING_MARKER_SUFFIX), MATCH_TIMEOUT_SECONDS);
            node.Stall(STALL_MILLISECONDS);
            WaitUntil(() => false, SETTLE_SECONDS);

            NetworkSession session = NetworkService.Session;
            bool hasSettled = WaitUntil(() => session.HasEnded || (session.Phase == SessionPhases.PAUSED && session.PausedForClientID == pausedClientID &&
                                                                  session.RestoringClientID == NetworkSession.NO_CLIENT), STEP_TIMEOUT_SECONDS);
            string detail = $"phase {session.Phase}, paused for {session.PausedForClientID}, restoring {session.RestoringClientID}, " +
                            $"reason {session.EndReason}, winner {session.WinnerClientID}";
            Console.WriteLine($"[{arguments.Name}] after the interrupted return: {detail}");
            report.Check(suite, "an interrupted restore leaves the match ended or paused again", hasSettled, detail);

            bool hasEnded = WaitUntil(() => session.HasEnded, MATCH_TIMEOUT_SECONDS / PLAYERS_PER_MATCH);
            report.Check(suite, "I win in the end", hasEnded && session.WinnerClientID == NetworkAuthority.LocalClientID, detail);
            Console.WriteLine($"[{arguments.Name}] end reason {session.EndReason}");
        }

        private void RunReturn()
        {
            string suite = arguments.Suite;

            if (!WaitAndCheck(() => NetworkService.Session.IsPlaying, STEP_TIMEOUT_SECONDS, "the match resumed after my reconnect"))
                return;

            WaitUntil(() => false, SETTLE_SECONDS);

            if (!WaitAndCheck(FindModels, STEP_TIMEOUT_SECONDS, "my player, my input and the opponent came back"))
                return;

            CheckObjectCounts();
            int expectedHealth = GameTables.Player.health - GameTables.WeaponAt(PISTOL_INDEX).damage;
            int expectedAmmo = GameTables.WeaponAt(PISTOL_INDEX).magazine - SHOTS_BEFORE_DROP;
            report.Check(suite, "my health is what it was when I dropped", me.Health == expectedHealth, $"{me.Health}, expected {expectedHealth}");
            report.Check(suite, "my ammo is what it was when I dropped", me.WeaponAt(PISTOL_INDEX).ammo == expectedAmmo, $"{me.WeaponAt(PISTOL_INDEX).ammo}, expected {expectedAmmo}");

            node.MoveTo(AWAY_X, AWAY_Z);
            bool isStillBuffed = me.SpeedMultiplier > NO_MULTIPLIER;
            bool hasExpired = WaitUntil(() => me.SpeedMultiplier == NO_MULTIPLIER, GameTables.PowerUp.duration + SETTLE_SECONDS);
            report.Check(suite, "my buff came back and then ran out", isStillBuffed && hasExpired, $"buffed {isStillBuffed}, expired {hasExpired}, {me.BuffSecondsLeft} s left");

            bool hasRespawned = WaitUntil(() => TryFindPowerUp() && powerUp.IsActive, GameTables.PowerUp.respawnMaxSeconds + STEP_TIMEOUT_SECONDS);
            report.Check(suite, "the power-up I host came back", hasRespawned, $"active {hasRespawned}");
            WaitUntil(() => !NetworkService.IsRunning || NetworkService.Session.HasEnded, STEP_TIMEOUT_SECONDS);
        }

        private void RunInterruptedReturn()
        {
            bool isRestoring = WaitUntil(() => NetworkService.IsHandshakeCompleted && NetworkService.Session.RestoringClientID == NetworkAuthority.LocalClientID,
                STEP_TIMEOUT_SECONDS);
            report.Check(arguments.Suite, "the server is restoring me", isRestoring, $"restoring {NetworkService.Session.RestoringClientID}");

            if (arguments.Suite == RETURN_CRASH_SUITE)
            {
                report.PrintSummary();
                Console.Out.Flush();
                Process.GetCurrentProcess().Kill();
            }

            NetworkService.Disconnect(DisconnectReason.Quit);
        }

        private void RunSpectate()
        {
            string suite = arguments.Suite;
            WaitUntil(() => NetworkService.IsHandshakeCompleted, STEP_TIMEOUT_SECONDS);
            report.Check(suite, "admitted as a spectator", NetworkAuthority.LocalRole == PeerRole.Spectator, $"role {NetworkAuthority.LocalRole}");
            NetworkService.Session.ConfirmStateSent(NetworkAuthority.LocalClientID);

            bool hasBothPlayers = WaitUntil(() =>
            {
                NetworkFactory.CollectModels(players);
                int initializedCount = 0;

                for (int i = 0; i < players.Count; i++)
                {
                    if (players[i].IsInitialized && players[i].Health > 0 && players[i].WeaponCount > 0)
                        initializedCount++;
                }

                return initializedCount == PLAYERS_PER_MATCH;
            }, STEP_TIMEOUT_SECONDS);

            report.Check(suite, "I see the full state of both players", hasBothPlayers, DescribePlayers());
        }

        private void RunStall()
        {
            if (!WaitForMatch())
                return;

            node.MoveTo(AWAY_X, AWAY_Z);
            WaitUntil(() => HasMarker(JOINING_MARKER_SUFFIX) || NetworkService.Session.HasEnded, MATCH_TIMEOUT_SECONDS);
            node.Stall(STALL_MILLISECONDS);
            WaitUntil(() => NetworkService.Session.HasEnded || !NetworkService.IsRunning, MATCH_TIMEOUT_SECONDS);
        }

        private void RunNoMatchmaker()
        {
            float elapsed = 0f;
            float longestFrame = 0f;

            while (elapsed < CONNECT_WATCH_SECONDS && !isConnectionLost)
            {
                float frameSeconds = node.Step();
                elapsed += frameSeconds;
                longestFrame = Math.Max(longestFrame, frameSeconds);
            }

            report.Check(arguments.Suite, "a missing matchmaker is reported within 6 s", isConnectionLost && elapsed < CONNECT_REPORT_SECONDS,
                $"reported {isConnectionLost} after {elapsed:0.0} s");
            report.Check(arguments.Suite, "connecting never freezes a frame", longestFrame < LONGEST_FRAME_SECONDS, $"longest frame {longestFrame:0.00} s");
        }

        private void RunCancelConnect()
        {
            WaitUntil(() => false, CANCEL_AFTER_SECONDS);
            bool wasConnecting = NetworkService.IsRunning && !isConnectionLost;
            NetworkService.Disconnect(DisconnectReason.Quit);
            WaitUntil(() => false, AFTER_CANCEL_SECONDS);
            report.Check(arguments.Suite, "cancelling while connecting stays quiet", wasConnecting && !NetworkService.IsRunning && !isConnectionLost,
                $"was connecting {wasConnecting}, running {NetworkService.IsRunning}, lost {isConnectionLost}");
        }

        private void RunExpire()
        {
            if (!WaitForMatch())
                return;

            CreateMarker(string.Empty);

            bool hasExpired = WaitUntil(() =>
            {
                input.RequestJump();
                return isConnectionLost;
            }, STEP_TIMEOUT_SECONDS);

            report.Check(arguments.Suite, "expired important packets raise ConnectionLostEvent", hasExpired && !NetworkService.IsRunning,
                $"lost {hasExpired}, running {NetworkService.IsRunning}");
        }

        private void RunSpawn()
        {
            if (!WaitForMatch())
                return;

            WaitUntil(() => false, SETTLE_SECONDS);
            report.Check(arguments.Suite, "the two players use different spawn points", me.SpawnIndex != opponent.SpawnIndex,
                $"mine {me.SpawnIndex} at ({me.PositionX}, {me.PositionZ}), opponent {opponent.SpawnIndex} at ({opponent.PositionX}, {opponent.PositionZ})");

            IReadOnlyList<SessionPeer> peers = NetworkService.Session.Peers;
            string description = string.Empty;
            int completeCount = 0;

            for (int i = 0; i < peers.Count; i++)
            {
                description += $"[client {peers[i].clientID} '{peers[i].name}' {(PeerRole)peers[i].role} connected {peers[i].isConnected}] ";

                if (!string.IsNullOrEmpty(peers[i].name) && peers[i].role == (int)PeerRole.Player && peers[i].isConnected)
                    completeCount++;
            }

            report.Check(arguments.Suite, "I know the name, role and connection of both players", completeCount == PLAYERS_PER_MATCH, description);
            WaitUntil(() => false, SETTLE_SECONDS);
        }

        private void RunQuit()
        {
            if (!WaitForMatch())
                return;

            WaitUntil(() => false, SETTLE_SECONDS);
            NetworkService.Disconnect(DisconnectReason.Quit);
        }

        private void RunBanned()
        {
            if (!WaitForMatch())
                return;

            WaitUntil(() => false, SETTLE_SECONDS);
            NetworkService.Chat.Submit(BANNED_TERM);
            WaitUntil(() => wasDisconnectedByServer || isConnectionLost, STEP_TIMEOUT_SECONDS);
            report.Check(arguments.Suite, "I am told that I was banned", wasDisconnectedByServer && serverDisconnectReason == DisconnectReason.Banned,
                $"notified {wasDisconnectedByServer} ({serverDisconnectReason}), connection lost {isConnectionLost}");
        }

        private void RunRemain()
        {
            if (!WaitForMatch())
                return;

            bool hasEnded = WaitUntil(() => NetworkService.Session.HasEnded, STEP_TIMEOUT_SECONDS);
            NetworkSession session = NetworkService.Session;
            bool isExpectedReason = session.EndReason == SessionEndReasons.OPPONENT_LEFT || session.EndReason == SessionEndReasons.OPPONENT_BANNED;
            report.Check(arguments.Suite, "the opponent's goodbye ends the match at once and I win", hasEnded && isExpectedReason &&
                session.WinnerClientID == NetworkAuthority.LocalClientID, $"phase {session.Phase}, reason {session.EndReason}, winner {session.WinnerClientID}");
            report.Check(arguments.Suite, "a goodbye is not reported as an abrupt disconnect", abruptDisconnectCount == 0, $"{abruptDisconnectCount} messages");
        }

        private void RunSurvive()
        {
            if (!WaitForMatch())
                return;

            CreateMarker(string.Empty);
            float start = node.ElapsedSeconds;
            bool hasEnded = WaitUntil(() => NetworkService.Session.HasEnded, STEP_TIMEOUT_SECONDS);
            float seconds = node.ElapsedSeconds - start;
            NetworkSession session = NetworkService.Session;
            report.Check(arguments.Suite, "without a reconnect window I win when the opponent times out", hasEnded &&
                session.EndReason == SessionEndReasons.OPPONENT_TIMED_OUT && session.WinnerClientID == NetworkAuthority.LocalClientID,
                $"phase {session.Phase}, reason {session.EndReason}, winner {session.WinnerClientID}");
            WaitUntil(() => abruptDisconnectCount > 0, SETTLE_SECONDS);
            report.Check(arguments.Suite, "I got the abrupt-disconnect message", abruptDisconnectCount == 1, $"{abruptDisconnectCount} messages");
            Console.WriteLine($"[{arguments.Name}] ended {seconds:0.0} s after the marker");
        }

        private bool WaitForMatch()
        {
            if (!WaitAndCheck(() => NetworkService.Session.IsPlaying, MATCH_TIMEOUT_SECONDS / PLAYERS_PER_MATCH, "the match started"))
                return false;

            return WaitAndCheck(FindModels, STEP_TIMEOUT_SECONDS, "both players and my input are spawned and initialised");
        }

        private bool WaitForPauseAndResume()
        {
            if (!WaitAndCheck(() => NetworkService.Session.Phase == SessionPhases.PAUSED, MATCH_TIMEOUT_SECONDS, "the match paused when the opponent dropped"))
                return false;

            CreateMarker(PAUSED_MARKER_SUFFIX);
            return WaitAndCheck(() => NetworkService.Session.IsPlaying, MATCH_TIMEOUT_SECONDS, "the match resumed when the opponent came back");
        }

        private void CheckObjectCounts()
        {
            NetworkFactory.CollectModels(players);
            NetworkFactory.CollectModels(inputs);
            report.Check(arguments.Suite, "there are still exactly two players and two inputs", players.Count == PLAYERS_PER_MATCH && inputs.Count == PLAYERS_PER_MATCH,
                $"{players.Count} players, {inputs.Count} inputs");
        }

        private bool FindModels()
        {
            bool hasLocalPlayer = PlayerRoster.TryGetLocalPlayer(out uint localNetworkID, out me) && me.IsInitialized;
            bool hasLocalInput = PlayerRoster.TryGetLocalInput(out input);
            opponent = null;
            NetworkFactory.CollectModels(players);

            for (int i = 0; i < players.Count; i++)
            {
                if (!ReferenceEquals(players[i], me) && players[i].IsInitialized)
                    opponent = players[i];
            }

            return hasLocalPlayer && hasLocalInput && opponent != null;
        }

        private bool TryFindPowerUp()
        {
            return PlayerRoster.TryGetPowerUp(out uint powerUpNetworkID, out powerUp);
        }

        private string DescribePlayers()
        {
            NetworkFactory.CollectModels(players);
            string description = $"{players.Count} players";

            for (int i = 0; i < players.Count; i++)
            {
                description += $"; '{players[i].DisplayName}' initialised {players[i].IsInitialized}, {players[i].Health} HP, {players[i].WeaponCount} weapons";
            }

            return description;
        }

        private static float ShortestInterval(IReadOnlyList<float> times)
        {
            float shortestInterval = float.MaxValue;

            for (int i = 1; i < times.Count; i++)
            {
                shortestInterval = Math.Min(shortestInterval, times[i] - times[i - 1]);
            }

            return shortestInterval;
        }

        private void CreateMarker(string suffix)
        {
            if (arguments.MarkerPath.Length > 0)
                File.WriteAllText(arguments.MarkerPath + suffix, arguments.Name);
        }

        private bool HasMarker(string suffix) => arguments.MarkerPath.Length > 0 && File.Exists(arguments.MarkerPath + suffix);

        private bool WaitAndCheck(Func<bool> condition, float timeoutSeconds, string checkName)
        {
            bool isMet = WaitUntil(condition, timeoutSeconds);
            report.Check(arguments.Suite, checkName, isMet, $"phase {NetworkService.Session.Phase}, running {NetworkService.IsRunning}");
            return isMet;
        }

        private bool WaitUntil(Func<bool> condition, float timeoutSeconds)
        {
            float elapsed = 0f;

            while (elapsed < timeoutSeconds)
            {
                if (condition())
                    return true;

                elapsed += node.Step();
            }

            return condition();
        }

        private void OnRemotePeerTimedOut(in RemotePeerTimedOutEvent remotePeerTimedOutEvent)
        {
            abruptDisconnectCount++;
        }

        private void OnConnectionLost(in ConnectionLostEvent connectionLostEvent)
        {
            isConnectionLost = true;
        }

        private void OnDisconnectedByServer(in DisconnectedByServerEvent disconnectedByServerEvent)
        {
            wasDisconnectedByServer = true;
            serverDisconnectReason = (DisconnectReason)disconnectedByServerEvent.reason;
        }
    }
}
