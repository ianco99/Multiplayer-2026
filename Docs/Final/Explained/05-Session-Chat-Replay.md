# Session, ping and disconnects, chat and bans, replay

## Session (root 1)

`NetBanana/Session/NetworkSession.cs` holds peers, `phase`, `winnerClientID`, `endReason`, pause data, `matchSeed` and `mapID`. Phases and end reasons are plain ints: the framework defines `WAITING_FOR_PLAYERS`, `PLAYING`, `PAUSED`, `ENDED` and a few end reasons, and the game adds its own from `FIRST_GAME_REASON` (`ShooterEndReasons.KILL = 100`). Nothing power-up related lives in the framework.

`SessionController` only runs on servers that call `Configure` (relay, Unity server), not on the matchmaker:

- all expected players connected → `PLAYING` with a seed (`MatchStartedEvent`);
- a player times out (> 5 s without ping) → the other wins (`OPPONENT_TIMED_OUT`), or with a reconnect window the match pauses instead;
- a player quits → the other wins;
- `DeclareWinner(winner, reason)` (Authority RPC) — in client authority only the loser may concede, so a client cannot declare itself winner;
- `ENDED` + `Match End Grace` → `MatchFinishedEvent`; the relay and the Unity server save their replay and exit.

## Ping and disconnects

`Ping/PingMonitor.cs`: every peer pings each connection every second; only Ping/Pong reset the timers. Client: no server ping for 3 s → disconnect + `ConnectionLostEvent`. Server: 5 s → `DisconnectTimeout` broadcast to the others, then the session rule above. Before a client's handshake completes it waits up to `Server Connect Retry Seconds`, so it can start before a slow Unity server.

`DisconnectNotify(reason, text)` is the voluntary message (Quit, Banned, MatchEnded, ServerShutdown...), sent Critical plus two Simple copies.

## Chat and bans

`NetworkChat` (root 2): `Submit(text)` is an Authority RPC; on the server `ChatModerator` checks `BannedTermsFilter` (terms from `Data/BannedTerms.txt`, case-insensitive). A hit bans the name forever in `BanRegistry` (`Data/BannedUsers.txt`), kicks the author with reason `Banned` and the term, and publishes nothing. Otherwise `Publish(sender, name, text)` (Everyone RPC) reaches every client as `ChatMessagePublishedEvent`. The matchmaker rejects banned names at handshake, so a banned player cannot queue again.

## Replay

"Store all messages and send them again" (Reply.txt F18):

- `ReplayRecorder` stores every primitive message this peer **sent** and **executed** (after decryption and ordering), with time and author. It runs on clients, the relay and the Unity server.
- `ReplayFile` writes them as `*.nbreplay` (magic `NBRP`, header with authority, transport, players, map, date).
- `ReplayPlayer` feeds the records back into the local `ReplicationInbox` at their recorded times. The viewer is a `ReplayViewer`: it accepts every write, sends nothing, and runs only mirrors (recorded requests would otherwise happen twice).
- The end screen's **Download replay** saves the client's recording to `%USERPROFILE%\Downloads\NetBanana\`; **Watch** in the menu plays a file. Servers save theirs in the matchmaker's `Data/Replays/`.

SyncLab `replay` plays a recording in a fresh process and checks the same final state, with the request not executed twice and the mirror and chat line exactly once.
