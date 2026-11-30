# Network factory, registry and authority

Files: `NetBanana/Factory/` (`NetworkFactory`, `NetworkRegistry`, `NetworkRecord`, `NetworkObjectAttribute`), `NetBanana/Authority/` (`NetworkAuthority`, `OwnerAuthorityAttribute`), Unity side `Assets/Shooter/View/Network/NetworkViewFactory.cs`.

## `NetworkRegistry` (root 0)

A synced list of `NetworkRecord { uint networkID; int typeID; int ownerClientID; int state; }` on the Critical stream. `state` has the highest `[Net]` id, so it is written last: a receiver never sees a record marked alive before its type and owner arrived. Records are never removed, only marked `STATE_DEAD`, so list indices never shift under a late packet.

## `NetworkFactory`

- `RegisterAssembly` scans for `[NetworkObject(typeID)]` models once and registers their RPCs.
- `Spawn(typeID, ownerClientID)` (registry authority only) adds a record, creates the model, registers it as a root (ids from 1000) and raises `NetworkObjectSpawnedEvent`.
- `RequestSpawn(typeID)` is how a client-authority client asks: an `Authority` RPC on the registry; the relay spawns with `owner = InvokingClientID`.
- After every pull, `Reconcile` compares records with live models: missing alive ones are created, dead ones destroyed (`NetworkObjectDespawnedEvent`). A relay that does not know a type (it never loads the game assembly) keeps it as a "foreign" root: it knows the owner and forwards its messages without a model.

## Model **and** view (PDF: the factory creates both)

`NetworkViewFactory` (Unity) listens to the spawn events on the main thread, looks up the prefab for the `typeID` in table `Network Prefabs View`, instantiates it and calls `INetworkView.Bind(networkID, model)` on every view component. The static roots get views the same way at startup: session (`SessionView`, type −1) and chat (`ChatView`, type −2). The registry has no view: it is the factory's own bookkeeping.

## `NetworkAuthority` — one table answering two questions

"May I simulate root R?" (`IsLocalAuthority`) and "may I accept this write from client S?" (`CanAcceptWrite`).

| Root | Server-authority match | Client-authority match (relay) |
|---|---|---|
| registry, session, chat | server | relay |
| players, power-up | server (Unity simulates them) | the owner client |
| `[OwnerAuthority]` roots (`PlayerInputModel`) | the owner client | the owner client |
| matchmaker ticket | matchmaker | — |
| spectator / replay viewer | owns nothing; replay viewer accepts everything | same |

**Restoring client.** In a client-authority match, a client that reconnects is the authority of nothing until its state has come back. It marks itself as restoring as soon as its handshake is accepted (`SessionController.ExpectRestore`), because the registry can arrive before the session says so. Without that, it would reset its own player to full health and send that to everyone. `MatchControllerArchitecture` initialises a spawned player only with `IsLocalAuthority`, and requests a player or input only if it does not already own one.

Game controllers never ask "am I the server?". They ask `IsLocalAuthority(root)` per root. The same `WeaponControllerArchitecture` therefore runs both players on the Unity server, and only the local player on a client-authority client. That is the key idea for the defence: one game code base, two authority models.
