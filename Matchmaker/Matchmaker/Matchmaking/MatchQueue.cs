using System;
using System.Collections.Generic;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Transport;

namespace Matchmaker.Matchmaking
{
    internal sealed class MatchQueue : IService
    {
        private const int PLAYERS_PER_MATCH = 2;

        public bool IsPersistance => false;

        private readonly Dictionary<(NetworkAuthorityMode authority, TransportKind transport), List<QueuedPlayer>> playersByQueue;

        public MatchQueue()
        {
            playersByQueue = new Dictionary<(NetworkAuthorityMode authority, TransportKind transport), List<QueuedPlayer>>();
        }

        public void Enqueue(QueuedPlayer player)
        {
            (NetworkAuthorityMode authority, TransportKind transport) queueKey = (player.Authority, player.Transport);

            if (!playersByQueue.TryGetValue(queueKey, out List<QueuedPlayer> players))
            {
                players = new List<QueuedPlayer>();
                playersByQueue.Add(queueKey, players);
            }

            players.Add(player);
        }

        public bool Remove(int clientID)
        {
            foreach (List<QueuedPlayer> players in playersByQueue.Values)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    if (players[i].ClientID != clientID)
                        continue;

                    players.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        public bool Contains(string playerName)
        {
            foreach (List<QueuedPlayer> players in playersByQueue.Values)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    if (string.Equals(players[i].Name, playerName, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }

            return false;
        }

        public void CollectPlayersOf(NetworkAuthorityMode authority, TransportKind transport, List<QueuedPlayer> queuedPlayers)
        {
            queuedPlayers.Clear();

            if (!playersByQueue.TryGetValue((authority, transport), out List<QueuedPlayer> players))
                return;

            for (int i = 0; i < players.Count; i++)
            {
                queuedPlayers.Add(players[i]);
            }
        }

        public bool TryTakeMatch(List<QueuedPlayer> matchedPlayers)
        {
            matchedPlayers.Clear();

            foreach (List<QueuedPlayer> players in playersByQueue.Values)
            {
                if (players.Count < PLAYERS_PER_MATCH)
                    continue;

                for (int i = 0; i < PLAYERS_PER_MATCH; i++)
                {
                    matchedPlayers.Add(players[0]);
                    players.RemoveAt(0);
                }

                return true;
            }

            return false;
        }
    }
}
