using System;
using System.Collections.Generic;
using ianco99.ToolBox.Services;
using Network;
using Network.BaseDLL;
using Network.Packets;
using UnityEngine;

namespace Gameplay
{
    public class RaceManager : MonoBehaviour
    {
        public static RaceManager Instance { get; private set; }

        private const int LAPS_TO_WIN = 3;

        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();

        private Dictionary<int, int> _lapsByCarId = new Dictionary<int, int>();
        private bool _raceOver = false;

        private void Awake()
        {
            Instance = this;
        }

        public int GetLapCount(int ownerClientId)
        {
            foreach (KeyValuePair<int, int> kv in _lapsByCarId)
            {
                if (!NetworkFactory.TryGet(kv.Key, out INetworkObject obj)) continue;
                if (obj.OwnerClientId == ownerClientId) return kv.Value;
            }
            return 0;
        }

        public int GetLeaderOwnerClientId()
        {
            int maxLaps = -1;
            int leaderId = -1;
            foreach (KeyValuePair<int, int> kv in _lapsByCarId)
            {
                if (kv.Value > maxLaps)
                {
                    maxLaps = kv.Value;
                    if (NetworkFactory.TryGet(kv.Key, out INetworkObject obj))
                        leaderId = obj.OwnerClientId;
                }
            }
            return leaderId;
        }

        public void OnCarCrossedFinishLine(int carNetworkId)
        {
            if (_raceOver) return;
            if (!NetworkService.IsServer) return;

            if (!_lapsByCarId.ContainsKey(carNetworkId))
                _lapsByCarId[carNetworkId] = 0;

            _lapsByCarId[carNetworkId]++;
            int lapCount = _lapsByCarId[carNetworkId];

            BroadcastLapCompleted(carNetworkId, lapCount);

            if (lapCount >= LAPS_TO_WIN)
            {
                _raceOver = true;
                BroadcastRaceFinished(carNetworkId);
            }
        }

        private void BroadcastLapCompleted(int carNetworkId, int lapCount)
        {
            NetLapCompleted msg = new NetLapCompleted();
            msg.carNetworkId = carNetworkId;
            msg.newLapCount = lapCount;
            byte[] payload = msg.Serialize();

            List<KeyValuePair<int, Client>> connections = new List<KeyValuePair<int, Client>>(NetworkService.Connections);
            for (int i = 0; i < connections.Count; i++)
            {
                if (connections[i].Value.ipEndPoint == null) continue;
                NetworkPacket packet = NetworkService.CustomPacket(
                    new PacketType(NetLapCompleted.ID),
                    PacketMetadata.Critical,
                    connections[i].Key,
                    payload);
                NetworkService.SendToConnection(packet, connections[i].Value.ipEndPoint);
            }
        }

        private void BroadcastRaceFinished(int winnerCarNetworkId)
        {
            NetRaceFinished msg = new NetRaceFinished();
            msg.winnerCarNetworkId = winnerCarNetworkId;
            byte[] payload = msg.Serialize();

            List<KeyValuePair<int, Client>> connections = new List<KeyValuePair<int, Client>>(NetworkService.Connections);
            for (int i = 0; i < connections.Count; i++)
            {
                if (connections[i].Value.ipEndPoint == null) continue;
                NetworkPacket packet = NetworkService.CustomPacket(
                    new PacketType(NetRaceFinished.ID),
                    PacketMetadata.Critical,
                    connections[i].Key,
                    payload);
                NetworkService.SendToConnection(packet, connections[i].Value.ipEndPoint);
            }
        }
    }
}
