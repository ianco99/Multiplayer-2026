# Test Analysis — SpawnRequest packets dropped on the client

**Log analyzed:** `C:\Users\Ian\AppData\LocalLow\DefaultCompany\MyTest\Player.log`
**Build:** `MyTest` standalone Windows player (`C:/Users/Ian/Image/2026/Multijugador/Buildinha/`), Unity 6000.3.11f1
**Session wall-clock:** ended ~`1780416233415` (epoch ms, from the `PlayerConnection::Cleanup` memory-leak dump at log line 2159)
**Verdict:** No crash, no exception. The session shut down cleanly. The functional failure is that **every inbound `SpawnRequest` (PacketType 120) is dropped by the client and never executed**, so relayed spawns never appear.

---

## 1. Reading this log correctly

`NetBananaConsole` routes **all** log levels through `Gameplay.NetworkConsole`, and `NetworkConsole.UnityError` (`NetworkConsole.cs:32`) calls `Debug.LogError`. As a result, ordinary `.Log()` lines and genuine `.Error()` lines **both render red with a stack trace** in `Player.log`. The red color is meaningless here — you have to read the message text and the trace frame (`NetworkConsole:UnityError` = was `.Error`, `NetworkConsole:UnityLog` = was `.Log`) to tell them apart.

A `Grep` for `Exception|NullReference|error CS|Corrupted|Timeout|Disconnect` returns **nothing** except a benign D3D12 info-queue message. There was no thrown error.

---

## 2. What actually happened in the session (timeline)

| Log lines | Event |
|-----------|-------|
| 1–44 | Engine boot (D3D12, PhysX, Input). |
| 45–193 | Client talks to the **matchmaker** at `192.168.0.217:12343`. Receives a first Critical packet (`route=FIRST`), acks it, prints the client list, `SEED:350`. Handshake with the matchmaker completes. |
| 195–304 | Matchmaker replies `NET SERVER REDIRECT: 192.168.0.217:12346` → `ServerRedirectHandler` → `NetworkStartup.OnServerRedirect` (`NetworkStartup.cs:109`). Scene load + `Redirecting!`. |
| 332–345 | After a 5 s coroutine wait, `SENDING HANDSHAKE WITH INFORMATION: 192.168.0.217 , 12346 , qwe` → `StartClientOnGameServer`. |
| 347–518 | Handshake with the **game server** at `192.168.0.217:12346` completes (`SEED:274`). |
| 532–2133 | ~22 cycles of `RECV 120 metadata=AcknowledgeCritical clientId=0` → "Handling acknowledgement packet". These are the **server acking the client's own outbound SpawnRequests** (the user pressed **G** repeatedly; see `NetworkStartup.cs:142`). This half works fine. |
| 2153–2159 | Clean shutdown begins (PhysX cleanup, Input shutdown, `PlayerConnection::Cleanup`). |
| **2164–2909** | **The failure.** A burst of inbound `RECV 120 metadata=Critical clientId=-1 from …:12346` packets (relayed SpawnRequests from *another* client) — every one logs `CRITICAL DROPPED`. |

The drop lines:

```
2164: CRITICAL DROPPED type=120 clientId=-1 packetId=16 lastId=0
2204: CRITICAL DROPPED type=120 clientId=-1 packetId=16 lastId=2
2261: CRITICAL DROPPED type=120 clientId=-1 packetId=17 lastId=0
2301: CRITICAL DROPPED type=120 clientId=-1 packetId=17 lastId=2
 …    (packetId 18,19,20,21,22,23 — each dropped twice, lastId=0 and lastId=2)
2883: CRITICAL DROPPED type=120 clientId=-1 packetId=23 lastId=2
```

Type 120 = `SpawnRequest` (`NetworkPacket.cs:35`). Each received packet is dropped **twice**, with two different `lastId` values (`0` and `2`). Both facts matter and have distinct root causes below.

---

## 3. Why the client receives `SpawnRequest` from `clientId=-1`

`SpawnRequest` is nominally client→server, so seeing the client *receive* one is surprising. The mechanism:

1. The dedicated game server (`Server/Server/Server.cs:19`) calls `NetworkService.EnableRelayMode()`.
2. When a client sends a `SpawnRequest`, the server's `OnReceiveData` takes the relay branch (`NetworkService.cs:465-471`): the type is Critical, non-Acknowledge, and `120` is **not** in `_nonForwardablePacketTypes` (`NetworkService.cs:39-54`), so it calls `RelayForward`.
3. `RelayForward` → `BroadcastExcept(packet, packet.clientId)` (`NetworkService.cs:335-346`). That method sets `packet.clientId = -1` (line 337) and forwards the **original packet, with its original `packetId`,** to every *other* connected client.

So the inbound `clientId=-1, type=120, Critical, packetId=16…23` packets in this log are SpawnRequests **originating from a second client** (a ParrelSync clone / second player), relayed by the game server. Their `packetId` is whatever the *origin* client's `PacketFactory` counter had reached (16+), because relay forwards the packet verbatim.

---

## 4. Root cause A — the contiguity gate can never be satisfied for a mid-stream / relayed sequence

`CriticalPacketHandler.HandleReceive` (`CriticalPacketHandler.cs:126-192`) gates execution on strict, per-`(clientId, PacketType)` **sequential** packet ids:

```csharp
// CriticalPacketHandler.cs:148
if (lastPacketIds[clientId][packetType] < netPacket.packetId || newEntry)
{
    if ((lastPacketIds[clientId][packetType] + 1) == netPacket.packetId || newEntry)
        executeFlag = true;                 // only the *next* id in sequence executes
    else
        // buffer into toExecutePackets, wait for the gap to fill
}
…
if (executeFlag) { … ExecutePendingPackets(clientId, packetType); }
else  NetBananaConsole.Error($"CRITICAL DROPPED … packetId={…} lastId={lastPacketIds[clientId][packetType]}");
```

Sequence ids are assigned **sender-side** by `PacketFactory.NextIdFor` (`PacketFactory.cs:23-32`): a per-process, per-`PacketType` monotonic counter starting at 0. It is **never reset or aligned to any particular receiver**.

The receiver only accepts `packetId == lastId + 1` (or a brand-new `(clientId,type)` entry via `newEntry`). With `lastId = 0` and an incoming `packetId = 16`, `0 + 1 == 16` is false, so the packet is filed into `toExecutePackets` as "pending, waiting for ids 1..15." Those 1..15 **never arrive at this client** (they were relayed before this client joined the game server, or simply went to other peers), so:

- `executeFlag` stays false → `CRITICAL DROPPED` is logged, and
- `ExecutePendingPackets` (`CriticalPacketHandler.cs:194`) only runs **after** a successful execute — since nothing ever executes, the pending buffer **never drains**. The spawn is lost permanently and silently leaks into the buffer.

**This is the core design flaw:** a Critical stream uses a global sender-side sequence, but any receiver that starts observing it mid-stream (relay fan-out, a late joiner, or a single dropped UDP datagram creating a gap) can never catch up. The "buffer until the gap fills" path has no timeout, no NACK, and no fast-forward, so one missing id wedges that `(clientId, PacketType)` stream forever.

> Note the asymmetry: the client's *outbound* SpawnRequests worked (lines 532–2133, server acked them) because that path doesn't go through this contiguity gate — it's the **inbound relayed** ones that wedge.

---

## 5. Root cause B — duplicate, independently-stateful handler subscriptions after redirect

This explains why every inbound packet is handled **twice**, with two divergent `lastId` values (`0` and `2`).

`InitializeConnection()` (`NetworkService.cs:98-105`) calls `PacketHandler.Init()` **and** `InitializeMetadataHandlers()` every time a connection is established:

```csharp
private void InitializeConnection()
{
    ServiceProvider.Instance.AddService<NetworkRandomRegistry>(new NetworkRandomRegistry());
    PacketHandler.Init();            // <-- news a fresh CriticalPacketHandler (ctor subscribes)
    InitializeMetadataHandlers();    // <-- subscribes ExecutePacket etc. again
}
```

It is called **twice** in a normal client session:

1. `StartClient(matchmaker)` → `InitializeConnection()` (`NetworkService.cs:69-80`)
2. After the redirect, `StartClientOnGameServer(gameServer)` → `InitializeConnection()` (`NetworkService.cs:302-310`)

`PacketHandler.Init()` (`PacketHandler.cs:31-60`) rebuilds the `_metadataHandlers` dictionary with **`new CriticalPacketHandler()`**, and that constructor subscribes to the `EventBus`:

```csharp
// CriticalPacketHandler.cs:26-32
public CriticalPacketHandler()
{
    EventBus.Subscribe<ReceivedFirstCriticalPacketEvent>(HandleFirstReceive);
    EventBus.Subscribe<ReceivedCriticalPacketEvent>(HandleReceive);
    EventBus.Subscribe<ReceivedAcknowledgeCriticalPacketEvent>(HandleReceiveAcknowledge);
    EventBus.Subscribe<SentCriticalPacketEvent>(HandleSend);
}
```

Nothing unsubscribes the previous instance. Rebuilding the dictionary drops the *reference* to instance #1, but the `EventBus` still holds a delegate to instance #1's `HandleReceive`, so **instance #1 is never GC'd and keeps receiving every event**. After one redirect there are **two live `CriticalPacketHandler` instances**, each with its **own** `lastPacketIds` dictionary → two `HandleReceive` calls per packet (the doubled `Handling critical packet` / `CRITICAL DROPPED` lines), tracking **independent** sequence state. The two different `lastId` values (`0` and `2`) are direct evidence of two independent counters that observed different prefixes of the relayed stream.

> The exact values `0` vs `2` depend on which earlier relayed spawns each instance happened to seed on (via the `newEntry` path) before the captured window — those seeding packets fall outside the part of the log that was retained, so I won't claim to derive `0`/`2` precisely. What the log *does* prove unambiguously is two live handlers with divergent state, which only the duplicate-subscription bug can produce.

### Same bug, second blast radius
`InitializeMetadataHandlers()` (`NetworkService.cs:135-142`) re-subscribes the **same `NetworkService` instance's** `ExecutePacket` method on the second call:

```csharp
EventBus.Subscribe<ExecutePacketEvent>(ExecutePacket);   // subscribed twice after redirect
```

So even once the id problem is fixed and a Critical packet *does* execute, `ExecutePacket` (`NetworkService.cs:233-265`) will run **twice** — calling `IMessageHandler.Handle` twice and raising `ProcessPacketEvent<T>` twice via reflection. For spawns that means **double-spawning**; the same doubling already applies to handshake/redirect handling and is a latent correctness bug independent of the drop.

---

## 6. Summary of findings

| # | Severity | Finding | Evidence |
|---|----------|---------|----------|
| A | **High** | Inbound relayed `SpawnRequest`s are permanently dropped: the receiver's strict `lastId + 1 == packetId` contiguity gate can't be met for a sender-side global sequence observed mid-stream; pending buffer never drains. | `CRITICAL DROPPED type=120 … packetId=16 lastId=0` (log 2164+); `CriticalPacketHandler.cs:148-190`; `PacketFactory.cs:23-32` |
| B | **High** | Duplicate handler subscriptions after redirect: `InitializeConnection()` re-runs `PacketHandler.Init()` + `InitializeMetadataHandlers()` without tearing down the prior connection, leaving two live `CriticalPacketHandler` instances and a doubled `ExecutePacket`. | Each `RECV` handled twice with `lastId=0` **and** `lastId=2`; `NetworkService.cs:98-105, 135-142, 302-310`; `CriticalPacketHandler.cs:26-32`; `PacketHandler.cs:52-59` |
| C | Medium (latent) | Because of B, once packets *do* execute, application side effects (spawns, handshake processing) fire twice. | `NetworkService.cs:141` subscribed on each `InitializeConnection` |
| D | Low (noise) | All log levels render as red errors, making real failures hard to spot. | `NetworkConsole.cs:32` |

## 7. What was NOT the problem
- No exception, crash, or corrupted-packet rejection occurred.
- The connect → matchmaker → redirect → game-server handshake flow worked end to end.
- The client's **outbound** SpawnRequests were sent and acked correctly (log 532–2133); only **inbound relayed** SpawnRequests fail.

## 8. Directions to consider (not implemented — analysis only)
These are options to weigh against the README TODO list, which records that *critical packets intentionally do not delete on ack* and that the reflection-based dispatch is deliberate. None of this has been applied.

- **Root cause A:** decide what "ordered Critical" should mean for a fan-out/relay receiver. Either (a) seed `lastPacketIds` to `packetId - 1` on the first packet seen for a `(clientId, type)` so a mid-stream start is accepted, (b) add a gap-recovery/NACK or a max-hold timeout that fast-forwards `toExecutePackets`, or (c) carry a relay-local resequenced id so each receiver sees a contiguous stream. For spawn specifically, consider whether it even needs strict per-type ordering.
- **Root cause B:** make connection teardown symmetric — unsubscribe/dispose the previous `CriticalPacketHandler` (and the other metadata handlers) and the `NetworkService` metadata subscriptions before re-`Init()`, or guard `PacketHandler.Init()` / `InitializeMetadataHandlers()` so they run once per process rather than once per connection.

*Generated by static analysis of the repo + `Player.log`. No source files were modified.*
