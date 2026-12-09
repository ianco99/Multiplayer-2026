# Handshake, encryption and transports

## Transports (strategy pattern)

`NetBanana/Transport/ITransport.cs` is the strategy; `[Transport(TransportKind.X)]` marks each implementation and `TransportFactory` finds them by reflection in BaseDLL. Everything above the transport talks in `int connectionID`s and `TransportEvent`s (`Connected`, `Data`, `Disconnected`), never in `IPEndPoint`s (Reply.txt 2.6 #1): UDP maps endpoints to ids, Steam maps connection handles to ids.

- `UdpTransport`: background receive thread into a `ConcurrentQueue` (the only place threads meet). Disables Windows' UDP connection-reset error, which used to kill the server's receive loop when a client vanished.
- `TcpTransport`: length-prefixed frames, `RequiresIntegrityCheck = false` (no checksums). It connects on a background thread so a missing matchmaker never freezes the game; a failure arrives as a normal `Disconnected` event, and closing during a connect is safe.
- `SteamTransport`: see `06-Matchmaker-Servers-Steam.md`.

`NetworkService` is now a thin facade (Reply.txt 2.6 #2): its old jobs live in `PeerRegistry`, `HandshakeProtocol`, `PingMonitor`, `PacketSender`, `PacketReceiver`, `DeliveryChannel`, `SnapshotTaker`, `RPCMapper`, `NetworkFactory` and `SessionController`, registered in a fixed order in `NetworkService.Init`.

## Handshake

`HandshakeClient(name, authority, transport, purpose, matchID, protocolVersion)` → the server's `IHandshakePolicy` decides (matchmaker: `MatchmakerHandshakePolicy`; game servers: `SessionHandshakePolicy`, which only admits the expected names, spectators, and the paused player on `Reconnect`) → `HandshakeServer(accepted, reason, clientID, role, connectionSeed, text)`. A rejection is sent three times and the connection is dropped a second later.

## Encryption (Reply.txt 2.3)

- **Keys in a fixed type order (2.3 #2).** It was a bug: keys were generated in the order message classes happened to be constructed, so two peers could derive different keys. Now every connection gets one key derived from its own seed, independent of message types.
- **Same keys for everyone (2.3 #4).** Partly a feature (a shared seed is how both ends agree), but every client got the same keys from a seed with only 1000 values (`DateTime.UtcNow.Millisecond`), so one client could read another's traffic. Now `NetworkRandomRegistry.CreateConnectionSeed` makes a full-range seed **per connection**, sent in that connection's handshake.
- **IV memo (2.3 #5).** The old code stored one IV per packet id forever (tens of thousands per match). Now the IV is computed when needed from (seed, direction, stream, packetID).

It is obfuscation as taught in class: the seed travels in clear inside the handshake. Say so at the defence.
