# Acceptance checklist (PDF → status → evidence)

✅ verified by running it · 🟡 built and partly verified · 👀 needs Ian (two PCs, Steam accounts, or eyes on the screen)

Updated on 2026-11-30 (stage S5). The bugs behind the changed rows, with before and after results, are in `PROGRESS.md`. The visual check is still pending.

## Deliverables

| # | Deliverable | Status | Evidence |
|---|---|---|---|
| A1 | Base library (one engine-free DLL) | ✅ | `BaseDLL.dll` netstandard2.1; used by SyncLab, matchmaker, relays and Unity |
| A2 | Matchmaker that opens **and closes** servers | ✅ | launches per (authority, transport), `close <id>`, `quit`, exit logging (SyncLab runs); max match time is built but was not run; clicking its window or a server's no longer freezes it (C5) |
| A3 | Authoritative server UDP | ✅ | Unity dedicated server build; bots 14/14 direct, 17/17 via matchmaker |
| A4 | Non-authoritative server UDP | ✅ | `RelayServer.Udp.exe` via matchmaker with SyncLab and Unity clients |
| A5 | Authoritative server Steam | 🟡 👀 | **passed on one PC**: 5 of 5 full bot matches through the matchmaker, and a killed client that reconnected (13/13). Two PCs and offline still to do |
| A6 | Non-authoritative server Steam | 🟡 👀 | **passed on one PC**: two clients (10/10), clients started 15 s before it (8/8), killed client and reconnect (15/15), quit and ban notices. Two PCs and offline still to do |
| A7 | Client-authority client | 🟡 | 28/11: two Unity clients connected, but **both spawned on the same spot** (B6, fixed). The headless game now uses different spawn points and passes the rules; two Unity clients still need to be looked at |
| A8 | Server-authority client | 🟡 | 28/11: Unity client against a bot. Player 2 faced the wall and turning lagged (A6 and A3, both fixed); bots confirm the facing fix, and turning needs the visual check |
| — | Releases named after the list + PDF | 🟡 | `package-release.ps1` (the 28/11 package launched its own `Servers/` copies); the v0.9 zips still have to be built and tested |

## Game

| Requirement | Status | Evidence |
|---|---|---|
| 2 capsule players, first person | 🟡 👀 | `Player.prefab` (capsule + CharacterController + camera for the local player); not looked at |
| 300 HP, move 15, jump 5 | ✅ | `Player.csv`; bots: "both players start with 300 HP", "server moved my capsule" |
| Pistol 12 / 0.4 s / 20, rifle 2 / 1.5 s / 70 | ✅ | `Weapons.csv`; the cadence **could be skipped** by pressing a weapon key (A1, fixed). Now `rules` checks both cadences (headless), `server-rules` checks the pistol's on the Unity server, and bots fire, empty the magazine and kill |
| Closed map with covers | 🟡 👀 | `Arena Blocks.csv` (walls, low and tall covers); not looked at |
| Power-up at a random reachable point; 30–45 s respawn; +50 % for 10 s | ✅ / 👀 | bots: "power-up spawned at a NavMesh point inside the arena"; `rules` (headless) measures ×1.5, 10 s and the 30–45 s respawn. Picking it up on the real server is part of the visual check |
| Switch weapon only on the ground | ✅ | bots: "weapon switch in the air is rejected" |
| Reload only while jumping | ✅ | bots: "reload on the ground is rejected", "jumping and reloading refilled the magazine" |
| First kill wins | ✅ | bots: "first kill ended the match", winner + reason `KILL` |
| Chat | 🟡 👀 | messages tested (SyncLab, spectators). The chat box reopened after every message (D1, fixed); needs the visual check |

## Framework

| Requirement | Status | Evidence |
|---|---|---|
| Only architectural + 14 primitive messages | ✅ | `PacketType` has handshake, ping/pong, disconnect notify/timeout, 14 `Replicate*`; nothing else |
| Important / Sortable / Simple / Encrypted / Critical | ✅ | SyncLab `delivery` under loss; encrypted `[Net]` string over UDP |
| Handshake carries UDP or Steam; no mixing | ✅ | `mm-queued` (different authorities never paired), ticket carries transport |
| Checksum | ✅ | `packet-format`: every single-bit flip and truncation rejected |
| Client drops after 3 s; server after 5 s, other wins | ✅ | kill tests. With `Reconnect Window` 0, the other player wins 5.1 s after the kill. The limits come from `Network.csv`. The abrupt-disconnect message is now sent for every abrupt loss (B5), and a voluntary quit over Steam no longer counts as abrupt (C6) |
| MVC; factory creates model **and** view | ✅ | `NetworkFactory` + `NetworkViewFactory` (chat and session views too) |
| `[Net]` on everything (collections, N-dim, nesting, visibility, base classes) | ✅ | `shapes` suite + 300 random rounds × 9 seeds |
| `[RPC]` with Harmony, any params, flags | ✅ | SyncLab RPC checks; Unity server mirrored `AnnounceRejection` to bots |
| Reflection keeps only roots; hash registry | ✅ | `SnapshotTaker.rootByID`; `Node` hashes (`02-Sync-Graph.md`) |
| Steamworks.NET, one client for both transports (strategy) | 🟡 👀 | `ITransport` + `TransportFactory`. SyncLab clients passed over Steam on one PC; the Unity client over Steam (two matches in a row) is part of the visual check |
| Replay download + load | ✅ | SyncLab `replay`; end screen **Download replay** 👀 |
| Banned terms → kick, notice, permanent ban | ✅ / 👀 | `net-basic`, `mm-banned`, and the ban notice on UDP and Steam (over Steam it used to be lost: C6). The notice on screen needs the visual check |

## Optionals

| # | Status | Evidence |
|---|---|---|
| O1 TCP matchmaker, no checksum | ✅ | TCP is now the default; bots 17/17 in 20 UDP matches and 5 Steam matches. A missing matchmaker is reported within 6 s instead of crashing or freezing (C1) |
| O2 English PDF in the repo | ✅ | `Docs/NetBanana-UserGuide.pdf` (no screenshots yet) |
| O3 Reconnect 120 s, pause, notice | 🟡 👀 | server authority: bots, over UDP and Steam. Client authority: reconnecting **created another player and reset HP and ammo** (B1, fixed); the real game now passes 15/15 headless over UDP and over Steam, and also when the returning player leaves during the restore (B3). The menu and the pause countdown need the visual check, and the packaged default of 120 s still has to be confirmed |
| O4 Spectator list | ✅ / 👀 | `spectate` 10/10 on the Unity server; in client authority a spectator could miss a player (B4, fixed; 20 of 20 joins). The list and camera need the visual check |
| O5 Files in chat | 🟡 👀 | transfer verified. Images are now shown automatically in the chat (D4); that, **Save** and **View** need the visual check. **Play** (mp3) needs Ian: there was no mp3 encoder to make a test file |
| O6 Database for replays and terms | ✅ / 👀 | `storage` suite + match → list → download, rerun on 30/11; menu **Replays** needs the visual check |

## Before the exam (👀)

1. Open the Unity project, run `Shooter/Set Up Everything`, play a match in the editor and in builds; adjust looks.
2. Two PCs on the same LAN: one matchmaker + one client per PC, all four combinations.
3. Steam: log in on both client PCs; play Auth-Steam and Relay-Steam, once with the internet unplugged (so far they have only passed on one PC, and online).
4. Run every executable once so Windows Firewall asks now, not during the demo.
5. Create the private exam repo and push the local `final` branch to it (`00-MasterPlan.md` §12.1, corrected). Never push it to the parciales repo. Check the course's policy on AI-assisted code first (§14, item 12).
