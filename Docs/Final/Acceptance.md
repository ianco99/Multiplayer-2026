# Acceptance checklist (PDF → status → evidence)

✅ verified by running it · 🟡 built and partly verified · 👀 needs Ian (two PCs, Steam accounts, or eyes on the screen)

## Deliverables

| # | Deliverable | Status | Evidence |
|---|---|---|---|
| A1 | Base library (one engine-free DLL) | ✅ | `BaseDLL.dll` netstandard2.1; used by SyncLab, matchmaker, relays and Unity |
| A2 | Matchmaker that opens **and closes** servers | ✅ | launches per (authority, transport), `close <id>`, `quit`, max match time, exit logging (SyncLab runs) |
| A3 | Authoritative server UDP | ✅ | Unity dedicated server build; bots 14/14 direct, 17/17 via matchmaker |
| A4 | Non-authoritative server UDP | ✅ | `RelayServer.Udp.exe` via matchmaker with SyncLab and Unity clients |
| A5 | Authoritative server Steam | 🟡 👀 | same server build with `--transport steam`; Steam game server start verified with the relay; Steam clients not tested |
| A6 | Non-authoritative server Steam | 🟡 👀 | `RelayServer.Steam.exe` starts a Steam game server and listens; clients not tested |
| A7 | Client-authority client | ✅ | 2 Unity clients through the relay (one power-up host, both connected until closed) |
| A8 | Server-authority client | ✅ | Unity client vs bot through matchmaker and Unity server |
| — | Releases named after the list + PDF | ✅ | `package-release.ps1`; the unzipped matchmaker launched its own `Servers/` copies |

## Game

| Requirement | Status | Evidence |
|---|---|---|
| 2 capsule players, first person | 🟡 👀 | `Player.prefab` (capsule + CharacterController + camera for the local player); not looked at |
| 300 HP, move 15, jump 5 | ✅ | `Player.csv`; bots: "both players start with 300 HP", "server moved my capsule" |
| Pistol 12 / 0.4 s / 20, rifle 2 / 1.5 s / 70 | ✅ | `Weapons.csv`; bots fire, empty the magazine, kill |
| Closed map with covers | 🟡 👀 | `Arena Blocks.csv` (walls, low and tall covers); not looked at |
| Power-up at a random reachable point; 30–45 s respawn; +50 % for 10 s | ✅ / 👀 | bots: "power-up spawned at a NavMesh point inside the arena"; respawn and buff covered by code, not observed in a run |
| Switch weapon only on the ground | ✅ | bots: "weapon switch in the air is rejected" |
| Reload only while jumping | ✅ | bots: "reload on the ground is rejected", "jumping and reloading refilled the magazine" |
| First kill wins | ✅ | bots: "first kill ended the match", winner + reason `KILL` |
| Chat | ✅ | SyncLab chat; spectator chat |

## Framework

| Requirement | Status | Evidence |
|---|---|---|
| Only architectural + 14 primitive messages | ✅ | `PacketType` has handshake, ping/pong, disconnect notify/timeout, 14 `Replicate*`; nothing else |
| Important / Sortable / Simple / Encrypted / Critical | ✅ | SyncLab `delivery` under loss; encrypted `[Net]` string over UDP |
| Handshake carries UDP or Steam; no mixing | ✅ | `mm-queued` (different authorities never paired), ticket carries transport |
| Checksum | ✅ | `packet-format`: every single-bit flip and truncation rejected |
| Client drops after 3 s; server after 5 s, other wins | ✅ | kill tests; Unity client got the abrupt-disconnect broadcast |
| MVC; factory creates model **and** view | ✅ | `NetworkFactory` + `NetworkViewFactory` (chat and session views too) |
| `[Net]` on everything (collections, N-dim, nesting, visibility, base classes) | ✅ | `shapes` suite + 300 random rounds × 9 seeds |
| `[RPC]` with Harmony, any params, flags | ✅ | SyncLab RPC checks; Unity server mirrored `AnnounceRejection` to bots |
| Reflection keeps only roots; hash registry | ✅ | `SnapshotTaker.rootByID`; `Node` hashes (`02-Sync-Graph.md`) |
| Steamworks.NET, one client for both transports (strategy) | 🟡 👀 | `ITransport` + `TransportFactory`; Steam client path not run |
| Replay download + load | ✅ | SyncLab `replay`; end screen **Download replay** 👀 |
| Banned terms → kick, notice, permanent ban | ✅ | `net-basic` + `mm-banned` |

## Optionals

| # | Status | Evidence |
|---|---|---|
| O1 TCP matchmaker, no checksum | ✅ | matchmaker `--transport tcp` + bots 17/17 |
| O2 English PDF in the repo | ✅ | `Docs/NetBanana-UserGuide.pdf` (no screenshots yet) |
| O3 Reconnect 120 s, pause, notice | ✅ | server authority (bots) and client authority (relay restore) |
| O4 Spectator list | ✅ | `spectate` suite 10/10 |
| O5 Files in chat | ✅ / 👀 | transfer verified; View/Play/Save buttons not clicked |
| O6 Database for replays and terms | ✅ / 👀 | `storage` suite + match → list → download; menu **Replays** not clicked |

## Before the exam (👀)

1. Open the Unity project, run `Shooter/Set Up Everything`, play a match in the editor and in builds; adjust looks.
2. Two PCs on the same LAN: one matchmaker + one client per PC, all four combinations.
3. Steam: log in on both client PCs; play Auth-Steam and Relay-Steam, once with the internet unplugged.
4. Run every executable once so Windows Firewall asks now, not during the demo.
