using System;
using System.Collections.Generic;
using Game.Simulation;
using NetBanana.Reflection;
using UnityEngine;

namespace Game.Model
{
    public sealed class UnitModel : MonoBehaviour
    {
        [Net(1001)] public int hp;
        [Net(1002)] public int x;
        [Net(1003)] public int y;

        public int ownerId = -1;

        private MapManager mapManager;

        private void Awake()
        {
            hp = 60;
            mapManager = FindFirstObjectByType<MapManager>();
        }

        public bool IsAlive =>  hp > 0;

        public List<Vector2Int> GetAvailableMoves()
        {
            return mapManager.GetAvailableMoves(this);
        }
    }
}
