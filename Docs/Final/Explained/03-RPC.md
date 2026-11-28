# RPCs with Harmony and primitive messages only

Files: `NetBanana/RPC/` — `RPCAttribute`, `RPCTarget`, `RPCMapper`, `RPCHarmonyPatch`, `RPCInvocationAssembler`, `RPCDescriptor`.

## Declaring

```csharp
[RPC(0, RPCTarget.Authority, PacketMetadata.Critical)]
[MethodImpl(MethodImplOptions.NoInlining)]
public void ReceiveDamage(int amount, int attackerClientID)
```

- Only `void` instance methods of root models; parameters can be anything `[Net]` can sync; no `ref`/`out`/`in`, no generics, no network objects as parameters (pass their id).
- `NoInlining` is required and checked: an inlined call never reaches the patched method.
- `RPCMapper.RegisterType` scans each type once (when the factory registers it) and throws on a bad signature.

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

Each argument `i` is flattened like a field, as primitive messages under

```
[rootID, RPC, rpcID, callID, i, ...sub-path]
```

and a final int message at `[rootID, RPC, rpcID, callID]` carries how many argument messages belong to the call (the invoke marker). Reliable RPCs travel on the Important-Sortable stream, so arguments always arrive before their marker.

`RPCInvocationAssembler` collects the pairs per (author, root, rpc, call), rebuilds the argument array with the same binder used for fields, and calls the method by reflection once the marker says everything arrived. Simple/Sortable calls are all-or-nothing and expire after `Simple RPC Seconds`; a Sortable call older than the last one executed is dropped.

## Receive checks

- An `Authority` call reaching a peer that is not the authority is dropped and logged.
- An `Everyone` mirror whose author is not the authority is dropped.
- Spectators may only call chat RPCs.
- Replay viewers run only mirrors, never recorded requests (otherwise a chat line or damage would happen twice).
