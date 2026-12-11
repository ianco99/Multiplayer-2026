# RPCs with Harmony and primitive messages only

Files: `NetBanana/RPC/` — `RPCMapper`, `RPCHarmonyPatch`, `RPCInvocationAssembler`, `RPCData`; `NetBanana/Sync/` — `RPCAttribute`, `RPCTarget`, `NetMethodsCache`.

## Declaring

```csharp
[RPC(0, RPCTarget.Authority, PacketMetadata.Critical)]
[MethodImpl(MethodImplOptions.NoInlining)]
public void ReceiveDamage(int amount, int attackerClientID)
```

- Only `void` instance methods of the root class (or its base classes).
- Parameters must be one of the 14 fundamental types: `sbyte`, `byte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `bool`, `char`, `string`. No enums, structs, classes or collections: pass ids and numbers. No `ref`/`out`/`in`, no generics.
- `NoInlining` is required and checked: an inlined call never reaches the patched method.
- The flags choose how the call travels: `Simple` (discardable), `Sortable`, `Important`, `ImportantSortable`, `Critical`, plus `Encrypted`. With no flags the RPC is `ImportantSortable`.

## Where the reflection lives

The reflection system only holds the roots. `RPCMapper` keeps no method or type tables: it reaches the root through `NetworkFactory` (`TryGetNetworkID` when sending, `TryGetModel` when receiving) and asks `NetMethodsCache` for the root's class.

`NetMethodsCache` is the counterpart of `NetFieldsCache`: the first time it sees a root type it walks the class and its base classes, validates every `[RPC]` method (it throws on a bad signature or a repeated id) and keeps one `RPCData` per method (`MethodInfo`, id, target, flags, parameter types). After that it finds a method by id (receiving) or by `MethodBase` (sending) in that short list.

`RPCMapper.PatchRPCs` runs when the factory registers a type or a model, and patches every RPC of the root type that Harmony has not patched yet.

## Targets

| Target | Called where the root's authority is | Called anywhere else |
|---|---|---|
| `Authority` (a request) | runs locally | forwarded to the authority, local body skipped |
| `Everyone` (a mirror) | runs locally and is mirrored to everyone else | forwarded to the authority, which runs it and mirrors it |

This is Ian's Request → Accepted pattern: `NetworkChat.Submit` (Authority) validates, then calls `NetworkChat.Publish` (Everyone).

## What Harmony does

`RPCMapper` patches each RPC with a **prefix** (`RPCHarmonyPatch.Prefix`, the only static class, because Harmony needs static patch methods; it only forwards). The prefix asks `RPCMapper.OnLocalInvocation` whether the original body should run: run and mirror, run only, or forward and skip.

When a received call is executed, `RPCMapper` arms a one-shot **invocation token** for that exact instance and method; the prefix consumes it and lets the body run without sending it again. RPCs called *inside* that body (for example the `Announce` inside `RequestColor` in SyncLab, or `DeclareWinner` after a kill) have no token and go out normally. There is no global "suppress" flag.

During execution `NetworkAuthority.InvokingClientID` is the author of the call, so bodies can check identity (`ReceiveDamage` requires `attackerClientID == InvokingClientID` for remote callers).

## On the wire (no RPC message type)

Each argument `i` is one primitive message, and a final int message (the invoke marker) carries how many arguments the call has:

```
argument i: [rootID, RPC, rpcID, callID, i]   = the argument's value
marker:     [rootID, RPC, rpcID, callID]      = argument count
```

Every message of the call carries exactly the RPC's flags:

| Flags | How the call behaves |
|---|---|
| `Simple` | may be lost; all-or-nothing, an incomplete call expires after `Simple RPC Seconds` |
| `Sortable` | may be lost; a call older than the last one executed for the same (author, root, RPC) is dropped |
| `Important` | resent until acknowledged; calls may run in a different order than they were sent |
| `ImportantSortable` | resent until acknowledged; calls run in send order |
| `Critical` | like `ImportantSortable`, sent immediately and kept |
| `Encrypted` | combines with any of the above |

`callID` comes from one counter per sender. `RPCInvocationAssembler` groups the messages by (author, root, rpc, call) in any arrival order (the marker may arrive first), ignores a repeated argument, and once the marker's count is reached builds the argument array directly from the values, checking each one against the parameter's type.

## Receive checks

- An `Authority` call reaching a peer that is not the authority is dropped and logged.
- An `Everyone` mirror whose author is not the authority is dropped.
- Spectators may only call chat RPCs.
- Replay viewers run only mirrors, never recorded requests (otherwise a chat line or damage would happen twice). The recorder stores the argument messages and the marker exactly as they arrived.
