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
| M4 | Matchmaker v2, relay servers, CSV blueprints | ⬜ | — |
| M5 | Steam transport | ⬜ | — |
| M6 | Unity game, UI, editor tools, build tools | ⬜ | — |
| M7 | Explanation docs, acceptance checklist | ⬜ | — |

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

## Log

- 2026-11-28 — Started. Branch `final` from `main`. Untracked `bin/`, `obj/`, `BaseDLL_Standalone.zip`, generated Unity csproj/slnx. Plan moved to `Docs/Final/00-MasterPlan.md`. Root `Final.sln` created.
- 2026-11-28 — M1: transports (UDP with reset fix, TCP), packet with `isEncrypted` byte + CRC-32 + rotate-xor, `TryDeserialize`, three delivery streams per connection, peers, handshake v2, ping monitor, disconnects, per-connection AES. Illegal message types deleted.
- 2026-11-28 — M2: `NetFieldsCache`, uint paths with reserved markers, `RootSnapshot` diff, `ReplicationBinder` with struct write-back, all collection kinds, `NetworkRegistry` + `NetworkFactory`, `NetworkAuthority`, full state.
- 2026-11-28 — M3: RPCs through Harmony prefix (Authority / Everyone, invocation token, assembler), generic `NetworkSession` + `SessionController`, `NetworkChat` + `BannedTermsFilter` + `BanRegistry`, replay recorder/file/player, `RelayForwarder` by owner.
- 2026-11-28 — Fix: BaseDLL now uses the `Lib.Harmony` 2.3.6 package. The old `lib/0Harmony.dll` was the net35 build and crashes on .NET 8 (`AccessTools` type initializer). Unity keeps its own plugin copy.
- 2026-11-28 — Fix: the relay forwarded only roots whose type it did not know; now it forwards every root it is not the authority of.
- 2026-11-28 — Fix: replay viewers skip recorded requests and run only mirrors.

## Needs Ian

- Read `Docs/Final/00-MasterPlan.md` §17 to see how each `Reply.txt` point was applied.
- `Multijugador-2026/Assets/Plugins/0Harmony.dll`: check in the Inspector that Unity uses the **net472 or netstandard2.0** build of Harmony 2.3.6, not net35 (the run will copy one in M6; confirm it loads in the Editor and in a server build).
