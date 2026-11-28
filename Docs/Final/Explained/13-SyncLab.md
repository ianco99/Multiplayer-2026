# SyncLab — how to prove each feature

SyncLab (`BaseDLL_Standalone/SyncLab`) is a console test lab. It replaces the missing test suite and doubles as a live demo at the defence. Every check prints `PASS` or `FAIL` and a `SUMMARY` line.

Run from `BaseDLL_Standalone/SyncLab/bin/Debug/net8.0` after `dotnet build Final.sln`.

## In-process suites (seconds)

```
SyncLab.exe --mode unit                       all suites
SyncLab.exe --mode unit --suite packet-format checksum: every single-bit flip and truncation rejected
SyncLab.exe --mode unit --suite delivery --seed 7   streams under 20 % loss, 10 % duplicates, reordering
SyncLab.exe --mode unit --suite shapes --seed 13    every [Net] shape, A3.1 shrink/regrow, 300 random rounds
```

`shapes` runs the real path: `RootSnapshot.Diff` → `PrimitiveMessageRegistry.Encode` → bytes → `TryDecode` → `ReplicationBinder.Apply`, then compares sender and receiver field by field (`DeepComparer`).

## Network scenarios (two or three processes on one PC)

| What | Commands (each in its own console) |
|---|---|
| Server authority: handshake, registry spawn, encrypted field, Sortable float, request RPC, mirrored RPC, chat, banned term | `SyncLab.exe --mode server --port 15501` · `SyncLab.exe --mode client --suite net-basic --port 15501 --name Ana` |
| Same over TCP (no checksums) | add `--transport tcp` to both |
| Client authority through the relay | `SyncLab.exe --mode server --authority client --players 2 --port 15502` · `... --mode client --authority client --suite relay-owner --port 15502 --name Bob` · `... --suite relay-observer --name Cara` |
| Client timeout (3 s) | start a server and `--suite timeout-client`, then kill the server |
| Server timeout (5 s) + winner | `--players 2`, two `timeout-client` clients, kill one |
| Replay | `net-basic` writes `--replay <file>`; then `SyncLab.exe --mode replay --suite replay --replay <file>` |
| Client started before its server | start the client, start the server 7 s later |

## Through the matchmaker

Point a data folder's `Blueprints/Servers.csv` at the executables to launch (see `Matchmaker/Matchmaker/Data/Blueprints/Servers.csv`), then:

```
Matchmaker.exe --port 15700 --data <folder>
SyncLab.exe --mode client --authority client --suite relay-owner    --port 15700 --via-matchmaker true --name Bob
SyncLab.exe --mode client --authority client --suite relay-observer --port 15700 --via-matchmaker true --name Cara
SyncLab.exe --mode client --suite mm-queued    --name Dan      stays queued: nobody with the same authority and transport
SyncLab.exe --mode client --suite mm-duplicate --name dan      rejected with NameTaken
SyncLab.exe --mode client --suite mm-banned    --name Mallory  rejected with Banned (name in BannedUsers.txt)
```

Type `list`, `close <match id>` or `quit` in the matchmaker console to see and close the servers it opened.
