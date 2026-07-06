using Game.Model;

namespace Game.Simulation
{
    public static class GameRules
    {
        public const int MapSize = 30;
        public const int UnitHp = 60;
        public const int CastleHp = 120;
        public const int ActionPointsPerTurn = 8;
        public const int MoveCost = 1;
        public const int CreateCost = 3;
        public const int AttackCost = 2;
        public const int SpawnRadius = 5;
        public const int UnitsPerFaction = 15;
        public const int MaxUnitSlots = 200;
        public const int InactiveFaction = -1;
        public const int NoWinner = -1;

        public static int ComputeDamage(int attackerHp, GameModel model)
        {
            int baseDamage = (attackerHp * 2) / 5;
            int roll = SyncedRandom.Range(model, 3, 10);
            return baseDamage + 3 + roll;
        }
    }
}
