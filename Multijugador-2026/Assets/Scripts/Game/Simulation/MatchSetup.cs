using Game.Model;
using Game.Net;

namespace Game.Simulation
{
    public static class MatchSetup
    {
        public static void Run(GameModel model, long seed)
        {
            SyncedRandom.Seed(model, seed);

            PlaceFactionUnits(model, 0, model.castles[0].x, model.castles[0].y);
            PlaceFactionUnits(model, 1, model.castles[1].x, model.castles[1].y);

            model.currentTurnFaction = 0;
            model.actionPointsRemaining = GameRules.ActionPointsPerTurn;
            model.winnerFaction = GameRules.NoWinner;
            model.matchPhase = MatchPhase.InProgress;
        }

        private static void PlaceFactionUnits(GameModel model, int factionId, int castleX, int castleY)
        {
            int placed = 0;

            while (placed < GameRules.UnitsPerFaction)
            {
                int offsetX = SyncedRandom.Range(model, -GameRules.SpawnRadius, GameRules.SpawnRadius);
                int offsetY = SyncedRandom.Range(model, -GameRules.SpawnRadius, GameRules.SpawnRadius);
                int x = castleX + offsetX;
                int y = castleY + offsetY;

                if (!GridMath.IsInsideMap(x, y))
                    continue;

                if (GridMath.ChebyshevDistance(x, y, castleX, castleY) > GameRules.SpawnRadius)
                    continue;

                if (model.IsOccupied(x, y))
                    continue;

                if (!NetworkFactory.TrySpawnUnit(model, factionId, x, y))
                    return;

                placed++;
            }
        }
    }
}
