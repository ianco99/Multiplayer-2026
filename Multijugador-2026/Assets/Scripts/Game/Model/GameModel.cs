using Game.Simulation;
using NetBanana.Reflection;

namespace Game.Model
{
    public sealed class GameModel
    {
        [Net(3000)] public UnitModel[] units;
        [Net(3001)] public CastleModel[] castles;
        [Net(3002)] public int currentTurnFaction;
        [Net(3003)] public int actionPointsRemaining;
        [Net(3004)] public int winnerFaction;
        [Net(3005)] public MatchPhase matchPhase;
        [Net(3006)] public long rngState;

        public GameModel()
        {
            units = new UnitModel[GameRules.MaxUnitSlots];
            for (int i = 0; i < units.Length; i++)
                units[i] = new UnitModel();

            castles = new CastleModel[2];

            castles[0] = new CastleModel();
            castles[0].factionId = 0;
            castles[0].hp = GameRules.CastleHp;
            castles[0].x = 0;
            castles[0].y = 0;

            castles[1] = new CastleModel();
            castles[1].factionId = 1;
            castles[1].hp = GameRules.CastleHp;
            castles[1].x = GameRules.MapSize - 1;
            castles[1].y = GameRules.MapSize - 1;

            currentTurnFaction = 0;
            actionPointsRemaining = GameRules.ActionPointsPerTurn;
            winnerFaction = GameRules.NoWinner;
            matchPhase = MatchPhase.WaitingForPlayers;
            rngState = 0;
        }

        public bool IsOccupied(int x, int y)
        {
            for (int i = 0; i < units.Length; i++)
            {
                UnitModel unit = units[i];
                if (unit.IsAlive && unit.x == x && unit.y == y)
                    return true;
            }

            for (int i = 0; i < castles.Length; i++)
            {
                if (castles[i].x == x && castles[i].y == y)
                    return true;
            }

            return false;
        }

        public bool TryGetUnitAt(int x, int y, out int slotIndex)
        {
            for (int i = 0; i < units.Length; i++)
            {
                UnitModel unit = units[i];
                if (unit.IsAlive && unit.x == x && unit.y == y)
                {
                    slotIndex = i;
                    return true;
                }
            }

            slotIndex = -1;
            return false;
        }

        public bool TryGetCastleAt(int x, int y, out int castleIndex)
        {
            for (int i = 0; i < castles.Length; i++)
            {
                if (castles[i].x == x && castles[i].y == y)
                {
                    castleIndex = i;
                    return true;
                }
            }

            castleIndex = -1;
            return false;
        }
    }
}
