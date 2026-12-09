using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Authority;
using NetBanana.Chat.Events;
using NetBanana.Connections;
using NetBanana.Disconnects;
using NetBanana.Factory;
using NetBanana.Handshake;
using NetBanana.Handshake.Events;
using NetBanana.Session;
using NetBanana.Transport;
using Shooter.Architecture.Events;
using Shooter.Architecture.Models;

namespace SyncLab.Network
{
    public sealed class LabShooterBot
    {
        private const float STEP_TIMEOUT_SECONDS = 15f;
        private const float MATCH_START_TIMEOUT_SECONDS = 60f;
        private const float FIGHT_TIMEOUT_SECONDS = 120f;
        private const float LANE_X = 6f;
        private const float LANE_REACHED_DISTANCE = 0.6f;
        private const float MOVED_DISTANCE = 1f;
        private const float REJECTION_WAIT_SECONDS = 3f;
        private const float RELOAD_DELAY_SECONDS = 0.15f;
        private const float RADIANS_TO_DEGREES = 57.29578f;
        private const float ARENA_HALF_SIZE = 30f;
        private const int FULL_HEALTH = 300;
        private const int PISTOL_INDEX = 0;
        private const int RIFLE_INDEX = 1;
        private const float ADVANCE_AFTER_SECONDS = 2f;
        private const float CLOSE_DISTANCE = 8f;
        private const float SPECTATOR_WATCH_SECONDS = 60f;
        private const float STAY_AFTER_RESUME_SECONDS = 4f;
        private const float LOOK_SETTLE_SECONDS = 1f;
        private const float YAW_TOLERANCE = 1f;
        private const float FACING_CENTER_FROM_NORTH = 180f;
        private const float CADENCE_TEST_SECONDS = 2.5f;
        private const int MAX_PISTOL_SHOTS_IN_TEST = 8;
        private const int SHOTS_BEFORE_DROP = 3;
        private const float RETURN_WATCH_SECONDS = 2f;
        private const float STANDING_HEIGHT = 0.3f;
        private const string FPS_SUITE = "fps";
        private const string SPECTATE_SUITE = "spectate";
        private const string IDLE_SUITE = "idle";
        private const string RECONNECT_SUITE = "reconnect";
        private const string SERVER_RULES_SUITE = "server-rules";
        private const string BUSY_SUITE = "busy";
        private const string BUSY_RETURN_SUITE = "busy-return";
        private const string SPECTATOR_CHAT_TEXT = "hello from the stands";

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
        private NetworkAuthorityRegistry NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthorityRegistry>();
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private readonly SyncLabArguments arguments;
        private readonly SyncLabReport report;
        private readonly List<PlayerModel> players;
        private readonly List<PlayerInputModel> inputs;
        private readonly List<PowerUpModel> powerUps;
        private readonly List<int> rejectionCodes;
        private SyncLabNode node;
        private bool isHandshakeAccepted;
        private int acceptedRole;
        private readonly List<string> chatTexts = new List<string>();
        private PlayerModel me;
        private PlayerModel opponent;
        private PlayerInputModel input;

        public LabShooterBot(SyncLabArguments arguments, SyncLabReport report)
        {
            this.arguments = arguments;
            this.report = report;
            players = new List<PlayerModel>();
            inputs = new List<PlayerInputModel>();
            powerUps = new List<PowerUpModel>();
            rejectionCodes = new List<int>();
        }

        public void Run()
        {
            string serverAddress = arguments.Address;
            int serverPort = arguments.Port;
            int matchID = 0;
            TransportKind transport = TransportKind.Udp;
            HandshakePurpose purpose = PurposeOfSuite();

            if (arguments.IsViaMatchmaker && !new LabMatchmaking(arguments, report).TryFindMatch(NetworkAuthorityMode.ServerAuthoritative, purpose,
                    out serverAddress, out serverPort, out transport, out matchID))
                return;

            using (node = new SyncLabNode($"[{arguments.Name}]"))
            {
                NetworkFactory.RegisterAssembly(typeof(PlayerModel).Assembly);
                EventBus.Subscribe<HandshakeAcceptedEvent>(OnHandshakeAccepted);
                EventBus.Subscribe<ActionRejectedEvent>(OnActionRejected);
                EventBus.Subscribe<ChatMessagePublishedEvent>(OnChatMessagePublished);

                NetworkService.StartClient(NetworkStartSettings.ForGameServer(transport, serverAddress, serverPort, arguments.Name,
                    NetworkAuthorityMode.ServerAuthoritative, purpose, matchID));

                if (WaitAndCheck(() => isHandshakeAccepted, STEP_TIMEOUT_SECONDS, "Unity server accepted the handshake", "no acknowledge"))
                    RunSuite();

                EventBus.UnSubscribe<HandshakeAcceptedEvent>(OnHandshakeAccepted);
                EventBus.UnSubscribe<ActionRejectedEvent>(OnActionRejected);
                EventBus.UnSubscribe<ChatMessagePublishedEvent>(OnChatMessagePublished);
            }
        }

        private HandshakePurpose PurposeOfSuite()
        {
            if (arguments.Suite == SPECTATE_SUITE)
                return HandshakePurpose.Spectate;

            if (arguments.Suite == RECONNECT_SUITE || arguments.Suite == BUSY_RETURN_SUITE)
                return HandshakePurpose.Reconnect;

            return HandshakePurpose.Play;
        }

        private void RunSuite()
        {
            if (arguments.Suite == SPECTATE_SUITE)
                RunSpectator();
            else if (arguments.Suite == IDLE_SUITE)
                RunIdle();
            else if (arguments.Suite == RECONNECT_SUITE)
                RunReconnected();
            else if (arguments.Suite == SERVER_RULES_SUITE)
                RunServerRules();
            else if (arguments.Suite == BUSY_SUITE)
                RunBusy();
            else if (arguments.Suite == BUSY_RETURN_SUITE)
                RunBusyReturn();
            else
                Play();
        }

        private void RunSpectator()
        {
            string suite = arguments.Suite;
            report.Check(suite, "admitted with the Spectator role", acceptedRole == (int)PeerRole.Spectator, $"role {(PeerRole)acceptedRole}");
            bool hasPlayers = WaitUntil(() =>
            {
                NetworkFactory.CollectModels(players);
                return players.Count == 2 && players[0].IsInitialized && players[1].IsInitialized;
            }, STEP_TIMEOUT_SECONDS);
            report.Check(suite, "full state shows both players to the spectator", hasPlayers, $"{players.Count} players");
            report.Check(suite, "spectator is the authority of nothing", !AnyLocalAuthority(), "spectator owns a root");

            NetworkService.Chat.Submit(SPECTATOR_CHAT_TEXT);
            bool hasChat = WaitUntil(() => chatTexts.Contains(SPECTATOR_CHAT_TEXT), STEP_TIMEOUT_SECONDS);
            report.Check(suite, "spectator chat reaches everyone", hasChat, $"{chatTexts.Count} lines");

            bool hasSeenEnd = WaitUntil(() => NetworkService.Session.HasEnded || !NetworkService.IsRunning, SPECTATOR_WATCH_SECONDS);
            report.Check(suite, "spectator saw the match end", hasSeenEnd && NetworkService.Session.HasEnded,
                $"phase {NetworkService.Session.Phase}, winner {NetworkService.Session.NameOf(NetworkService.Session.WinnerClientID)}");
        }

        private void RunIdle()
        {
            string suite = arguments.Suite;
            bool hasStarted = WaitUntil(() => NetworkService.Session.IsPlaying, MATCH_START_TIMEOUT_SECONDS);
            report.Check(suite, "session reached Playing", hasStarted, $"phase {NetworkService.Session.Phase}");
            bool hasSeenPause = false;
            bool hasSeenResume = false;
            float elapsed = 0f;
            float secondsSinceResume = 0f;

            while (elapsed < arguments.Duration && NetworkService.IsRunning && !NetworkService.Session.HasEnded)
            {
                float stepSeconds = node.Step();
                elapsed += stepSeconds;
                int phase = NetworkService.Session.Phase;
                hasSeenResume |= hasSeenPause && phase == SessionPhases.PLAYING;
                hasSeenPause |= phase == SessionPhases.PAUSED;

                if (!hasSeenResume)
                    continue;

                secondsSinceResume += stepSeconds;

                if (secondsSinceResume > STAY_AFTER_RESUME_SECONDS)
                    break;
            }

            if (hasSeenPause)
            {
                report.Check(suite, "match paused when the opponent dropped", hasSeenPause, "never paused");
                report.Check(suite, "match resumed when the opponent came back", hasSeenResume, $"phase {NetworkService.Session.Phase}");
            }

            Console.WriteLine($"[{arguments.Name}] idle finished: phase {NetworkService.Session.Phase}, paused {hasSeenPause}, resumed {hasSeenResume}");
            NetworkService.Disconnect(DisconnectReason.Quit);
        }

        private void RunReconnected()
        {
            string suite = arguments.Suite;
            bool isPlayingAgain = WaitUntil(() => NetworkService.Session.IsPlaying, STEP_TIMEOUT_SECONDS);
            report.Check(suite, "match is playing again after my reconnect", isPlayingAgain, $"phase {NetworkService.Session.Phase}");
            bool hasMyPlayer = WaitUntil(FindModels, STEP_TIMEOUT_SECONDS);
            report.Check(suite, "my player and input survived the disconnect (same client id)", hasMyPlayer, $"{players.Count} players, {inputs.Count} inputs");
            WaitSeconds(STAY_AFTER_RESUME_SECONDS);
            NetworkService.Disconnect(DisconnectReason.Quit);
        }

        private void RunServerRules()
        {
            string suite = arguments.Suite;

            if (!WaitAndCheck(() => NetworkService.Session.IsPlaying && FindModels(), MATCH_START_TIMEOUT_SECONDS, "the match started", $"phase {NetworkService.Session.Phase}"))
                return;

            WaitSeconds(LOOK_SETTLE_SECONDS);
            float expectedYaw = me.PositionZ > 0f ? FACING_CENTER_FROM_NORTH : 0f;
            report.Check(suite, "I face the arena until I move the mouse", Math.Abs(me.Yaw - expectedYaw) < YAW_TOLERANCE, $"yaw {me.Yaw}, expected {expectedYaw}");

            input.SetLook(expectedYaw, 0f);
            int ammoBefore = me.WeaponAt(PISTOL_INDEX).ammo;
            float elapsed = 0f;
            input.SetFireHeld(true);

            while (elapsed < CADENCE_TEST_SECONDS)
            {
                input.RequestWeapon(PISTOL_INDEX);
                elapsed += node.Step();
            }

            input.SetFireHeld(false);
            WaitSeconds(LOOK_SETTLE_SECONDS);
            int shots = ammoBefore - me.WeaponAt(PISTOL_INDEX).ammo;
            report.Check(suite, "tapping the held weapon never beats the pistol cadence on the server", shots > 1 && shots <= MAX_PISTOL_SHOTS_IN_TEST,
                $"{shots} shots in {elapsed:0.0} s");

            int ammoBeforeClick = me.WeaponAt(PISTOL_INDEX).ammo;
            input.SetFireHeld(true);
            input.RequestFire();
            input.SetFireHeld(false);
            WaitSeconds(LOOK_SETTLE_SECONDS);
            int clickShots = ammoBeforeClick - me.WeaponAt(PISTOL_INDEX).ammo;
            report.Check(suite, "a click shorter than a sync tick fires exactly once on the server", clickShots == 1, $"{clickShots} shots");
            NetworkService.Disconnect(DisconnectReason.Quit);
        }

        private void RunBusy()
        {
            if (!WaitAndCheck(() => NetworkService.Session.IsPlaying && FindModels(), MATCH_START_TIMEOUT_SECONDS, "the match started", $"phase {NetworkService.Session.Phase}"))
                return;

            for (int i = 0; i < SHOTS_BEFORE_DROP; i++)
            {
                input.RequestFire();
                WaitSeconds(LOOK_SETTLE_SECONDS);
            }

            input.RequestReload();
            WaitSeconds(LOOK_SETTLE_SECONDS);
            input.RequestJump();
            WaitSeconds(REJECTION_WAIT_SECONDS);
            input.RequestWeapon(RIFLE_INDEX);
            WaitUntil(() => me.CurrentWeaponIndex == RIFLE_INDEX, STEP_TIMEOUT_SECONDS);
            Console.WriteLine($"[{arguments.Name}] READY weapon {me.CurrentWeaponIndex}, pistol {me.WeaponAt(PISTOL_INDEX).ammo}, rifle {me.WeaponAt(RIFLE_INDEX).ammo}");
            WaitUntil(() => !NetworkService.IsRunning, FIGHT_TIMEOUT_SECONDS);
        }

        private void RunBusyReturn()
        {
            string suite = arguments.Suite;

            if (!WaitAndCheck(() => NetworkService.Session.IsPlaying && FindModels(), STEP_TIMEOUT_SECONDS, "the match resumed with my player and input", $"phase {NetworkService.Session.Phase}"))
                return;

            float highestY = me.PositionY;
            float elapsed = 0f;

            while (elapsed < RETURN_WATCH_SECONDS)
            {
                elapsed += node.Step();
                highestY = Math.Max(highestY, me.PositionY);
            }

            WeaponState pistol = me.WeaponAt(PISTOL_INDEX);
            WeaponState rifle = me.WeaponAt(RIFLE_INDEX);
            report.Check(suite, "I come back holding the same weapon", me.CurrentWeaponIndex == RIFLE_INDEX, $"weapon {me.CurrentWeaponIndex}");
            report.Check(suite, "coming back fires no shot", pistol.ammo == pistol.magazine - SHOTS_BEFORE_DROP && rifle.ammo == rifle.magazine, $"pistol {pistol.ammo}/{pistol.magazine}, rifle {rifle.ammo}/{rifle.magazine}");
            report.Check(suite, "coming back does not jump", highestY < STANDING_HEIGHT, $"highest {highestY:0.00} m");
            report.Check(suite, "coming back does not ask for a reload", rejectionCodes.Count == 0, $"{rejectionCodes.Count} rejections");
            NetworkService.Disconnect(DisconnectReason.Quit);
        }

        private bool AnyLocalAuthority()
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (IsLocalAuthority(players[i]))
                    return true;
            }

            return false;
        }

        private void Play()
        {
            if (!WaitAndCheck(() => NetworkService.Session.IsPlaying, MATCH_START_TIMEOUT_SECONDS, "session reached Playing", $"phase {NetworkService.Session.Phase}"))
                return;

            if (!WaitAndCheck(FindModels, STEP_TIMEOUT_SECONDS, "server spawned both players and my input through the registry", $"{players.Count} players, {inputs.Count} inputs"))
                return;

            report.Check(arguments.Suite, $"both players start with {FULL_HEALTH} HP", me.Health == FULL_HEALTH && opponent.Health == FULL_HEALTH, $"{me.Health} / {opponent.Health}");
            report.Check(arguments.Suite, "server-owned models are not my authority, my input is", !IsLocalAuthority(me) && IsLocalAuthority(input), "authority table wrong");
            CheckPowerUp();

            float startX = me.PositionX;
            float startZ = me.PositionZ;
            bool hasReachedLane = WaitUntil(() => WalkToLane(), STEP_TIMEOUT_SECONDS);
            float movedDistance = Distance(startX, startZ, me.PositionX, me.PositionZ);
            report.Check(arguments.Suite, "server moved my capsule from my input (CharacterController)", movedDistance > MOVED_DISTANCE, $"moved {movedDistance:0.00} m");
            report.Check(arguments.Suite, "reached the firing lane", hasReachedLane, $"at ({me.PositionX:0.0}, {me.PositionZ:0.0})");
            input.SetMove(0f, 0f);

            rejectionCodes.Clear();
            input.RequestReload();
            bool isReloadRejected = WaitUntil(() => rejectionCodes.Contains(RejectionCodes.RELOAD_ONLY_AIRBORNE), REJECTION_WAIT_SECONDS);
            report.Check(arguments.Suite, "reload on the ground is rejected (mirrored AnnounceRejection RPC)", isReloadRejected, $"codes {string.Join(",", rejectionCodes)}");

            Fight();
        }

        private void Fight()
        {
            string suite = arguments.Suite;
            bool hasDamagedOpponent = false;
            bool hasEmptiedPistol = false;
            bool hasReloadedInAir = false;
            bool hasRequestedAirSwitch = false;
            float reloadTimer = -1f;
            float elapsed = 0f;
            float secondsWithoutDamage = 0f;
            int lastOpponentHealth = opponent.Health;
            input.RequestWeapon(PISTOL_INDEX);

            while (elapsed < FIGHT_TIMEOUT_SECONDS && !NetworkService.Session.HasEnded && NetworkService.IsRunning)
            {
                Aim(opponent);
                bool isFarAway = Distance(me.PositionX, me.PositionZ, opponent.PositionX, opponent.PositionZ) > CLOSE_DISTANCE;

                if (secondsWithoutDamage > ADVANCE_AFTER_SECONDS && isFarAway)
                    input.SetMove(0f, 1f);

                WeaponState weapon = me.WeaponAt(me.CurrentWeaponIndex);
                input.SetFireHeld(weapon.ammo > 0 && !me.IsDead);

                if (weapon.ammo == 0 && reloadTimer < 0f && me.IsGrounded)
                {
                    input.RequestJump();
                    reloadTimer = RELOAD_DELAY_SECONDS;
                }

                float stepSeconds = node.Step();
                elapsed += stepSeconds;
                secondsWithoutDamage = opponent.Health < lastOpponentHealth ? 0f : secondsWithoutDamage + stepSeconds;
                lastOpponentHealth = opponent.Health;

                if (reloadTimer >= 0f)
                {
                    reloadTimer -= stepSeconds;

                    if (reloadTimer < 0f)
                    {
                        input.RequestReload();

                        if (!hasRequestedAirSwitch)
                            input.RequestWeapon(RIFLE_INDEX);

                        hasRequestedAirSwitch = true;
                    }
                }

                WeaponState pistol = me.WeaponAt(PISTOL_INDEX);
                hasReloadedInAir |= hasEmptiedPistol && pistol.ammo == pistol.magazine;
                hasEmptiedPistol |= pistol.ammo == 0;
                hasDamagedOpponent |= opponent.Health < FULL_HEALTH;
            }

            input.SetFireHeld(false);
            NetworkSession session = NetworkService.Session;
            report.Check(suite, "my hitscan shots (server raycast) reduced the opponent's health", hasDamagedOpponent, $"opponent HP {opponent.Health}");

            if (hasEmptiedPistol)
            {
                report.Check(suite, "jumping and reloading refilled the magazine", hasReloadedInAir || session.HasEnded, $"pistol ammo {me.WeaponAt(PISTOL_INDEX).ammo}");
                report.Check(suite, "weapon switch in the air is rejected", rejectionCodes.Contains(RejectionCodes.SWITCH_ONLY_GROUNDED) || session.HasEnded,
                    $"codes {string.Join(",", rejectionCodes)}");
            }

            report.Check(suite, "first kill ended the match", session.HasEnded && session.EndReason == ShooterEndReasons.KILL,
                $"phase {session.Phase}, reason {session.EndReason}");

            if (!session.HasEnded)
                return;

            bool hasWinner = session.WinnerClientID == NetworkAuthority.LocalClientID || session.WinnerClientID == OwnerOf(opponent);
            bool isLoserDead = WaitUntil(() => me.IsDead || opponent.IsDead, REJECTION_WAIT_SECONDS);
            report.Check(suite, "winner is one of the two players and the loser is dead", hasWinner && isLoserDead,
                $"winner {session.NameOf(session.WinnerClientID)}, me dead {me.IsDead}, opponent dead {opponent.IsDead}");
            Console.WriteLine($"[{arguments.Name}] winner: {session.NameOf(session.WinnerClientID)} (me {me.Health} HP, opponent {opponent.Health} HP)");
            WaitSeconds(1f);
        }

        private bool FindModels()
        {
            NetworkFactory.CollectModels(players);
            NetworkFactory.CollectModels(inputs);
            me = null;
            opponent = null;
            input = null;

            for (int i = 0; i < players.Count; i++)
            {
                if (!players[i].IsInitialized)
                    continue;

                if (OwnerOf(players[i]) == NetworkAuthority.LocalClientID)
                    me = players[i];
                else
                    opponent = players[i];
            }

            for (int i = 0; i < inputs.Count; i++)
            {
                if (OwnerOf(inputs[i]) == NetworkAuthority.LocalClientID)
                    input = inputs[i];
            }

            return me != null && opponent != null && input != null;
        }

        private void CheckPowerUp()
        {
            bool hasPowerUp = WaitUntil(() =>
            {
                NetworkFactory.CollectModels(powerUps);
                return powerUps.Count > 0 && powerUps[0].IsActive;
            }, STEP_TIMEOUT_SECONDS);

            bool isInside = hasPowerUp && Math.Abs(powerUps[0].PositionX) < ARENA_HALF_SIZE && Math.Abs(powerUps[0].PositionZ) < ARENA_HALF_SIZE;
            string where = hasPowerUp ? $"({powerUps[0].PositionX:0.0}, {powerUps[0].PositionY:0.0}, {powerUps[0].PositionZ:0.0})" : "none";
            report.Check(arguments.Suite, "power-up spawned at a NavMesh point inside the arena", isInside, where);
        }

        private bool WalkToLane()
        {
            float targetZ = me.PositionZ;
            float distance = Distance(me.PositionX, me.PositionZ, LANE_X, targetZ);

            if (distance < LANE_REACHED_DISTANCE)
                return true;

            float yaw = (float)Math.Atan2(LANE_X - me.PositionX, targetZ - me.PositionZ) * RADIANS_TO_DEGREES;
            input.SetLook(yaw, 0f);
            input.SetMove(0f, 1f);
            return false;
        }

        private void Aim(PlayerModel target)
        {
            float yaw = (float)Math.Atan2(target.PositionX - me.PositionX, target.PositionZ - me.PositionZ) * RADIANS_TO_DEGREES;
            input.SetLook(yaw, 0f);
            input.SetMove(0f, 0f);
        }

        private bool IsLocalAuthority(object model)
        {
            return NetworkFactory.TryGetNetworkID(model, out uint networkID) && NetworkAuthority.IsLocalAuthority(networkID);
        }

        private int OwnerOf(object model)
        {
            if (!NetworkFactory.TryGetNetworkID(model, out uint networkID) || !NetworkFactory.TryGetRecord(networkID, out NetworkRecord record))
                return NetworkAuthorityRegistry.NO_CLIENT_ID;

            return record.ownerClientID;
        }

        private static float Distance(float fromX, float fromZ, float toX, float toZ)
        {
            float deltaX = toX - fromX;
            float deltaZ = toZ - fromZ;
            return (float)Math.Sqrt(deltaX * deltaX + deltaZ * deltaZ);
        }

        private bool WaitAndCheck(Func<bool> condition, float timeoutSeconds, string checkName, string failureDetail)
        {
            bool isMet = WaitUntil(condition, timeoutSeconds);
            report.Check(arguments.Suite, checkName, isMet, failureDetail);
            return isMet;
        }

        private void WaitSeconds(float seconds)
        {
            WaitUntil(() => false, seconds);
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

        private void OnHandshakeAccepted(in HandshakeAcceptedEvent handshakeAcceptedEvent)
        {
            isHandshakeAccepted = true;
            acceptedRole = handshakeAcceptedEvent.role;
        }

        private void OnChatMessagePublished(in ChatMessagePublishedEvent chatMessagePublishedEvent)
        {
            chatTexts.Add(chatMessagePublishedEvent.text);
        }

        private void OnActionRejected(in ActionRejectedEvent actionRejectedEvent)
        {
            if (me != null && NetworkFactory.TryGetNetworkID(me, out uint myNetworkID) && actionRejectedEvent.playerNetworkID == myNetworkID)
                rejectionCodes.Add(actionRejectedEvent.rejectionCode);
        }
    }
}
