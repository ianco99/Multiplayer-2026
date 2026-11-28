# Final Multiplayer 2026 — Progress

Branch: `final` (local, not pushed). Plan: `Docs/Final/00-MasterPlan.md` (§17 answers Reply.txt, §18 is this run).

Legend: ✅ done and verified · 🟡 written, partly verified · ⬜ not started · ❌ blocked

## Milestones

| # | Milestone | State | Verified by |
|---|---|---|---|
| M0 | Branch, progress log, repo hygiene, `Final.sln`, docs folder | ✅ | `dotnet build Final.sln` |
| M1 | BaseDLL transport + packet layer (transports, packet, delivery streams, peers, handshake, ping, disconnect, encryption) | ✅ | SyncLab `packet-format`, `delivery` (seeds 1,2,3,7,42), `net-basic` over UDP and TCP, timeouts |
| M2 | Sync graph v2, registry, factory, authority | ✅ | SyncLab `shapes` (11 checks, 300 random rounds × 9 seeds), `net-basic`, `relay-*` |
| M3 | RPC v2, session, chat + bans, replay, relay forwarding | ✅ | SyncLab `net-basic`, `relay-owner` + `relay-observer`, `replay`, timeout kills |
| M4 | Matchmaker v2, relay servers, CSV blueprints | ✅ | matchmaker + launched `RelayServer.Udp.exe` + 2 clients; server-authority match via a launched server; rejections; `close`/`quit` kill servers |
| M5 | Steam transport | 🟡 | `RelayServer.Steam.exe` starts a Steam game server and listens (no Steam client needed); clients need Steam running, **not tested yet** |
| M6 | Unity game, UI, editor tools, build tools | ✅ | Unity batch compile + `Shooter/Set Up Everything` + 3 player builds; bots vs the built Unity server (14/14, 17/17 via matchmaker); Unity clients in both authority modes |
| M7 | Explanation docs, acceptance checklist | ✅ | `Docs/Final/Explained/`, `Docs/Final/Acceptance.md`, user guide PDF, release script |

## SyncLab results (last run)

| Suite | How | Result |
|---|---|---|
| `packet-format` | in-process | 232/232 single-bit flips rejected, truncations rejected, `isEncrypted` byte first |
| `delivery` | in-process, 20 % loss, 10 % dup, reorder | every stream exactly-once / in-order, nothing pending, criticals saved |
| `shapes` | in-process, through the real primitive encoders | all 14 primitives, enums, private base fields, structs in structs, structs in lists, N-dim + jagged arrays, `List<List<>>`, Queue, Stack, `Dictionary<string, List<struct>>`, `Dictionary<enum,int>`, struct keys, null transitions, A3.1 shrink/regrow, late-join full state |
| `net-basic` | 2 processes, UDP and TCP | handshake, registry spawn, encrypted string, Sortable float, request RPC, nested Everyone RPC, chat, banned term → kick with reason Banned |
| `relay-owner` / `relay-observer` | 3 processes, client authority | owner spawns via `RequestSpawn`, state forwarded by owner, observer's request reaches the owner, mirror reaches the observer |
| timeouts | kill -9 | client drops 3 s after the last server ping; server drops a killed player at 5 s and the other wins |
| `replay` | record in `net-basic`, play in a fresh process | same final state; request not run twice; mirror and chat line exactly once |
| matchmaker, client authority | matchmaker + launched relay + 2 clients (`--via-matchmaker true`) | paired, ticket has authority/transport/port, relay forwards, relay saves its replay and exits, matchmaker logs the exit |
| matchmaker, server authority | matchmaker + launched SyncLab server + 2 clients | 15/15 each |
| `mm-queued` | server-authority and client-authority clients at once | neither is paired with the other |
| `mm-duplicate` / `mm-banned` | name already connected / name in `BannedUsers.txt` | rejected with `NameTaken` / `Banned`, no ticket |
| `close 1` / `quit` | console commands | relay killed, clients detect it in 3 s; quit kills the remaining server; no leftover processes |
| Steam relay | `RelayServer.Steam.exe` alone | Steam game server + listen socket open, wait timeout, clean exit |
| Steam client without Steam running | `--transport steam` | clear error, `ConnectionLostEvent`, no crash |
| client before its server | client starts 7 s before the server | waits (connect-retry window) and plays normally |
| `bot` vs built Unity server | `AuthoritativeServer.exe` + 2 × `SyncLab.exe --mode bot` | 14/14 each: spawn at 300 HP, server moves capsules from input, NavMesh power-up, grounded reload and airborne switch rejected, airborne reload refills, hits, first kill ends, server saves replay and quits |
| `bot` through the matchmaker | matchmaker launches the Unity server | 17/17 each |
| Unity client (server authority) vs bot | `NetBananaArena.exe --auto-play Carl` + bot | menu → matchmaker → Arena scene → game server, stays connected all match, gets the abrupt-disconnect and shutdown notices |
| 2 Unity clients (client authority) | `--auto-play` × 2, matchmaker launches the relay | both connect through the relay, exactly one hosts the power-up, relay times them out after they close, saves replay, exits |
| O4 spectator | 2 idle bots + `--suite spectate` through the matchmaker | 10/10: list of running matches by authority, joins as Spectator, full state shows both players, owns nothing, chat works, sees the end |
| O3 reconnect (server authority) | kill one bot mid-match, window 30 s, `--suite reconnect` | pause on drop, rejoin through the matchmaker with purpose Reconnect, same client id and player, resume (6/6 + 7/7) |
| O3 reconnect (client authority) | real relay, holder + dropper (killed) + returner (`restore-*` suites) | relay pauses, returner gets the same id, the holder sends everything it holds and confirms, relay resumes; returner's cube keeps label and position and its authority comes back (7/7, 9/9) |
| O6 database | `storage` unit suite + matchmaker with `Use Database` + bots + `mm-replays` | terms seeded once, bans across connections, a match stores its replay, a client lists it and downloads 18,891 bytes in 197 chunks |
| O1 TCP matchmaker | matchmaker `--transport tcp`, game over UDP | 17/17 each |
| O5 files in chat | `net-basic` | 1000 random bytes in 11 Base64 chunks arrive intact |
| O2 release + guide | `package-release.ps1`, then the unzipped matchmaker | it launches its own `Servers/` copies; bots 17/17 |

## Log

- 2026-11-28 — Started. Branch `final` from `main`. Untracked `bin/`, `obj/`, `BaseDLL_Standalone.zip`, generated Unity csproj/slnx. Plan moved to `Docs/Final/00-MasterPlan.md`. Root `Final.sln` created.
- 2026-11-28 — M1: transports (UDP with reset fix, TCP), packet with `isEncrypted` byte + CRC-32 + rotate-xor, `TryDeserialize`, three delivery streams per connection, peers, handshake v2, ping monitor, disconnects, per-connection AES. Illegal message types deleted.
- 2026-11-28 — M2: `NetFieldsCache`, uint paths with reserved markers, `RootSnapshot` diff, `ReplicationBinder` with struct write-back, all collection kinds, `NetworkRegistry` + `NetworkFactory`, `NetworkAuthority`, full state.
- 2026-11-28 — M3: RPCs through Harmony prefix (Authority / Everyone, invocation token, assembler), generic `NetworkSession` + `SessionController`, `NetworkChat` + `BannedTermsFilter` + `BanRegistry`, replay recorder/file/player, `RelayForwarder` by owner.
- 2026-11-28 — Fix: BaseDLL now uses the `Lib.Harmony` 2.3.6 package. The old `lib/0Harmony.dll` was the net35 build and crashes on .NET 8 (`AccessTools` type initializer). Unity keeps its own plugin copy.
- 2026-11-28 — Fix: the relay forwarded only roots whose type it did not know; now it forwards every root it is not the authority of.
- 2026-11-28 — Fix: replay viewers skip recorded requests and run only mirrors.
- 2026-11-28 — M4: `MatchmakerTicket` root (100000 + clientID, owner only, ordered stream, status written last) and `MatchmakerClient` in BaseDLL; matchmaker app (`MatchQueue` by authority + transport, `TicketRegistry`, `MatchmakerHandshakePolicy`, `MatchLauncher` + `RunningMatch`, `ServerCatalog` from `Servers.csv`, settings from `Matchmaker.csv`, console `list` / `close <id>` / `quit`); `ServerLaunchArguments` shared by matchmaker, relay and Unity server; `RelayServer.Core` + `.Udp` + `.Steam`. Old `Server/` relay removed.
- 2026-11-28 — Fix: the session only runs on servers that call `SessionController.Configure` (the matchmaker no longer "starts a match" when two clients connect). Pending RPCs of a removed peer are forgotten in `NetworkService`.
- 2026-11-28 — M5: official Steamworks.NET standalone 2025.165.0 (Windows x64, MIT) in `BaseDLL_Standalone/lib/Steamworks/`; `SteamTransport` (game server mode with anonymous logon, client mode with `ConnectByIPAddress`, `IP_AllowWithoutAuth = 2`, poll group, callback kept in a field). Each exe references `Steamworks.NET` directly because the SDK leaves a project's raw DLL references out of `deps.json`.
- 2026-11-28 — Fix: a client whose transport drops (Steam missing, TCP closed) now raises `ConnectionLostEvent`.
- 2026-11-28 — Fix: a client started before its server no longer times out after 3 s; before the handshake the limit is `Server Connect Retry Seconds`, and the timer resets when the handshake completes.
- 2026-11-28 — M6: old racing/4X game removed (git history keeps it). `Shooter.Architecture` (engine-free models, rules, tables, `ShooterGameplay`, `MenuGameplay`, persistent `ClientSession`), `Shooter.View` (Unity controllers for input/CharacterController/raycasts/NavMesh, views, runtime UI, `NetworkViewFactory`), `Shooter.Editor` (prefab + scene builders, project setup, build tools for the server and both clients). Steamworks.NET + `steam_api64.dll` in `Assets/Plugins`. CSV tables in `StreamingAssets/Blueprints`.
- 2026-11-28 — SyncLab `bot` mode compiles the game's architecture sources and plays real matches against the Unity server. `--auto-play <name>` / `--matchmaker-port` launch flags on the client for unattended tests.
- 2026-11-28 — Fix: in client authority both clients could host the power-up; the host is now chosen once both players are in the session, and never if one exists.
- 2026-11-28 — O3, O4 and O1 verified end to end against the built Unity server (bot suites `spectate`, `idle`, `reconnect`).
- 2026-11-28 — O2: English user guide (`Docs/UserGuide/NetBanana-UserGuide.md` → `Docs/NetBanana-UserGuide.pdf`, rendered with headless Chrome). `package-release.ps1` builds the eight release zips named after the PDF list (self-contained .NET apps, Unity builds, matchmaker with its `Servers/` folder) plus the PDF.
- 2026-11-28 — O5: files in chat (`ChatFileUploader`, `ChatFileStore`, `ChatFile`, four new chat RPCs, server validation) and the Unity chat file UI (send, save, view png/jpg, play mp3).
- 2026-11-28 — O6: LiteDB 5.0.21 (MIT) `NetworkDatabase` with short-lived direct connections; bans as a strategy (`BanFileStorage` / `BanDatabaseStorage`); `ChatModerator.UseStorage` and `ReplayRecorder.SaveServerReplay` used by relay and Unity server; `--database` launch argument; ticket replay list + chunked download (`MatchmakerClient` reassembles); menu **Replays** button. Fix: `Everyone` RPCs on owner-only roots now reach only the owner.
- 2026-11-28 — O3 client authority verified (relay restore flow).
- 2026-11-28 — M7: `Docs/Final/Explained/` (packets and delivery, sync graph, RPC, factory and authority, session/chat/replay, matchmaker/servers/Steam, game MVC, handshake/encryption/transports, SyncLab guide). Project `CLAUDE.md` rewritten for the new layout.

## Needs Ian

- **Look at the game.** Open the project, run `Shooter/Set Up Everything` if the prefabs/scenes are missing, then play: menu layout, camera feel, mouse sensitivity (`Player.csv` → Look Sensitivity), colours (`Block Kinds View.csv`), blaster position on the camera (`PrefabBuilder` → `weaponOffset`). Nothing visual was checked by eye.
- **One unexplained stall:** in one run the Unity server stopped sending for > 3 s a few seconds into the match (both clients timed out); it did not happen again in four runs. That run sent the server log through the matchmaker's stdout pipe (`-logFile -`); the later runs used a log file. If it shows up again, check whether the matchmaker's log pipe is involved.
- Files in chat: the transfer is tested, the Unity buttons are not (View png/jpg and especially **Play mp3** in a Windows build need a manual check).
- The user guide has no screenshots yet; add a few English ones if you want them.
- O6: the Unity menu's **Replays** list was compiled but not clicked. Set `Reconnect Window` to 120 in `Matchmaker/Matchmaker/Data/Blueprints/Matchmaker.csv` to demo O3 (it is 0 for the mandatory behaviour).

- Read `Docs/Final/00-MasterPlan.md` §17 to see how each `Reply.txt` point was applied.
- **Steam client test** (needs Steam running and logged in): start `RelayServer.Steam.exe --port 15800 --player-names A,B`, then two `SyncLab.exe --mode client --authority client --transport steam --port 15800 --suite relay-owner --name A` / `relay-observer --name B`. Same on two PCs with `--address <server IP>`, once with the internet unplugged.
- `BaseDLL_Standalone/BaseDLL/lib/0Harmony.dll` (old net35 build) is no longer referenced; delete it if you agree.
- `Multijugador-2026/Assets/Plugins/0Harmony.dll`: check in the Inspector that Unity uses the **net472 or netstandard2.0** build of Harmony 2.3.6, not net35 (the run will copy one in M6; confirm it loads in the Editor and in a server build).
