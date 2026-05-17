# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Repository layout

Three sibling components share one networking core. Edits to the core must be redeployed to the consumers as a binary — there is no project reference.

- `BaseDLL_Standalone/` — netstandard2.1 class library containing the networking core (the Unity asmdef `BaseDLL.asmdef` in `Source/BaseDLL/` mirrors the same source tree). Built artifact: `bin/Release/netstandard2.1/BaseDLL.dll`.
- `Matchmaker/Matchmaker/` — net8.0 console executable that references `BaseDLL.dll` from a local `lib/` folder and runs as the standalone matchmaking process (`Program.cs` loops `Matchmaker.Tick()` every 200ms).
- `Multijugador-2026/` — Unity 6000.3.11f1 project. `Assets/Plugins/BaseDLL.dll` is the same binary, copied in.

When `BaseDLL` source changes, the `.dll` must be rebuilt and re-copied to `Matchmaker/Matchmaker/lib/BaseDLL.dll`, `Matchmaker/Matchmaker/bin/Release/net8.0/BaseDLL.dll`, and `Multijugador-2026/Assets/Plugins/BaseDLL.dll`. The current git status frequently shows all three DLLs as modified together for this reason.

A `TollBox` (sic) assembly (`ianco99.ToolBox.*` namespaces — `Services`, `Events`, `DataFlow`, `Scheduling`, `Pool`) provides the cross-cutting infrastructure used by everything: `ServiceProvider.Instance.GetService<T>()` for service location, `EventBus.Raise/Subscribe` for the pub/sub backbone, `TaskerScheduler` for delayed callbacks. `NetBanana.Logs.NetBananaConsole` is the logger.

## Build & run

```powershell
# Build the core DLL (run from BaseDLL_Standalone/)
dotnet build BaseDLL.sln -c Release

# Build & run the matchmaker (run from Matchmaker/Matchmaker/)
dotnet build Matchmaker.sln -c Release
dotnet run -c Release        # or run bin\Release\net8.0\Matchmaker.exe directly
```

The matchmaker hard-codes `port = 12345` and spawns `Server.exe` per match (see `ServerInfo` in `Matchmaker.cs`). The Unity client connects via the UI (`NetworkScreen.cs`) — IP/port/username are entered at runtime. `NetworkStartup.cs` (in `Assets/Scripts/Gameplay/`) has an `IsServer` toggle for running the Unity project itself as a server on port 5005.

There is no test suite — Unity Test Framework is installed as a package but no tests are checked in.

For running multiple Unity client instances locally, the project includes ParrelSync (`Assets/Plugins/ParrelSync`); clone folders `Multijugador-2026_clone_0` and `_clone_1` are gitignored.

## Packet pipeline (the central abstraction)

Everything else hangs off this. The wire format is `NetworkPacket` (`packets/NetworkPacket.cs`) — a struct with `PacketType`, `[Flags] PacketMetadata`, `packetId`, `clientId`, `payload`, and two checksums computed by `ProcessChecksum`. Two checksums are verified on deserialize; failure returns `PacketType.CorruptedMessage` (silently dropped in `NetworkService.OnReceiveData`).

`PacketMetadata` is a flags enum combining delivery semantics: `Simple | Sortable | Important | Critical | Acknowledge | Encrypted` (plus precomputed combinations like `ImportantSortable = 6`, `AcknowledgeCritical = 24`). The metadata flags — **not** the `PacketType` — pick the reliability handler.

Inbound flow on every received packet (`NetworkService.OnReceiveData` → `PacketHandler.HandlePacket`):

1. If `Encrypted` flag → `NetworkRandomRegistry.DecryptPayload` (AES, per-client key/IV registry keyed by `clientId`).
2. Metadata flags dispatch to a `Received*PacketEvent` raised on the `EventBus`. The metadata-handler dictionary (`SimplePacketHandler`, `ImportantPacketHandler`, `CriticalPacketHandler`, etc. in `packets/Metadata/`) subscribes to those events and implements ack/retry/dedupe per reliability tier.
3. The critical-first path (`HandleFirstPacket` — used when `clientId` is not yet in `Connections`) raises `ReceivedFirstCriticalPacketEvent`, which eventually fires `ExecuteFirstCriticalPacketEvent` and lands in `NetworkService.ExecuteFirstPacket`.
4. After per-type `IMessageHandler.Handle` runs, `ExecuteFirstPacket` uses reflection to raise a generic `ProcessPacketEvent<TMessage>` so application code can subscribe to a specific packet type (e.g. `EventBus.Subscribe<ProcessPacketEvent<NetMatchRequest>>(...)` in `Matchmaker.cs`).

To add a new packet type:

1. Add the enum value in `PacketType` (`NetworkPacket.cs`).
2. Add an `IMessage` class under `Messages/` (e.g. `NetMatchRequest.cs`) with `LoadData`/`Serialize`/`LogData`.
3. Register the message in `PacketHandler.Init()`'s `_messageHandlers` dictionary.
4. Add an `IMessageHandler` under `Messages/Handlers/` for server-side side effects, and register it in `NetworkService._messageHandlers`.
5. Add a `BuildXxx` factory method on `PacketFactory` so callers don't manually construct metadata flags.

## Identity & lifecycle

- `NetworkService` is the singleton entry point (registered in `ServiceProvider`). `StartClient(ip, port, name)` sends a critical `MatchRequest` packet as the bootstrap. `StartServer(port)` initializes a `ServerManager` and `NetworkRandomRegistry`. The matchmaker is just `StartServer(12345)` plus a `ProcessPacketEvent<NetMatchRequest>` subscriber.
- `Connections` is a `Dictionary<int, Client>` keyed by `clientId`. Server-side `ServerManager` assigns IDs sequentially via `_currentClientId++` during `AddClient`. Clients store `-1` as the "Server" peer in their own `Connections` table.
- `ServerManager.Tick` enforces two timeouts per PDF spec: > 5s without ping = disconnect, > 30s without activity = AFK disconnect. `NetworkService.MAX_TIMEOUT_SECONDS = 3000` exists in parallel but the removal loop is currently inert (the call to `RemoveClient` is commented out).
- The encryption seed (`RandSeed`) is generated server-side from `DateTime.UtcNow.Millisecond` and propagated to each client in the handshake-server packet; both sides call `NetworkRandomRegistry.SetSeed(seed, clientId, isServer)` to derive per-client AES key/IV.

## Conventions to follow

- Service access: always `ServiceProvider.Instance.GetService<T>()` via a property accessor at the top of the class (matches the pattern in `NetworkService`, `Matchmaker`, `ServerManager` etc.). Don't pass services as constructor args.
- Application code reacts to packets by subscribing to `ProcessPacketEvent<TYourMessage>` on the `EventBus`. Don't add cases to `NetworkService._messageHandlers` for gameplay — that dictionary is for core protocol handling.
- The `NetworkPacket` struct is pooled via `ConcurrentPool` inside `PacketFactory`. Build packets via `PacketFactory.BuildXxx` / `GetCustomPacket`, never `new NetworkPacket(...)`.
- The README's TODO list tracks active design decisions (e.g. critical packets intentionally do not delete on ack, AES IV registry is implemented, reflection-based packet dispatch is the chosen approach). Check it before "fixing" things that look unfinished.

## Coding rules (strict)

- **No LINQ.** Do not add `using System.Linq;`. Do not use LINQ extension methods (`.ToList()`, `.Where()`, `.Select()`, `.FirstOrDefault()`, etc.) anywhere. Snapshot a collection for safe iteration with `new List<T>(collection)`; search with an explicit `foreach`.
- **No code comments.** Do not add `//` line comments, `/* */` blocks, or XML doc comments in new or edited code. Names must carry the meaning. Existing `TODO:` comments in legacy code may stay unless the surrounding code is being rewritten.
