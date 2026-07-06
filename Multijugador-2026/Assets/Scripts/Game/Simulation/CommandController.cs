using Game.Model;
using Game.Net;

namespace Game.Simulation
{
    public static class CommandController
    {
        public static bool TryValidate(GameModel model, int actingFaction, GameCommand command, out string reason)
        {
            reason = string.Empty;

            if (model.matchPhase != MatchPhase.InProgress)
            {
                reason = "Match is not in progress";
                return false;
            }

            if (command.Type == CommandType.EndTurn)
            {
                if (actingFaction != model.currentTurnFaction)
                {
                    reason = "Not your turn";
                    return false;
                }

                return true;
            }

            if (actingFaction != model.currentTurnFaction)
            {
                reason = "Not your turn";
                return false;
            }

            if (command.ActorUnitId < 0 || command.ActorUnitId >= model.units.Length)
            {
                reason = "Invalid actor";
                return false;
            }

            UnitModel actor = model.units[command.ActorUnitId];

            if (actor.factionId != actingFaction)
            {
                reason = "Actor does not belong to you";
                return false;
            }

            if (!GridMath.IsInsideMap(command.TargetX, command.TargetY))
            {
                reason = "Target is outside the map";
                return false;
            }

            if (!GridMath.IsAdjacent(actor.x, actor.y, command.TargetX, command.TargetY))
            {
                reason = "Target is not adjacent";
                return false;
            }

            switch (command.Type)
            {
                case CommandType.Move: return ValidateMove(model, command, out reason);
                case CommandType.Create: return ValidateCreate(model, command, out reason);
                case CommandType.Attack: return ValidateAttack(model, actingFaction, command, out reason);
            }

            reason = "Unknown command type";
            return false;
        }

        private static bool ValidateMove(GameModel model, GameCommand command, out string reason)
        {
            reason = string.Empty;

            if (model.actionPointsRemaining < GameRules.MoveCost)
            {
                reason = "Not enough action points";
                return false;
            }

            if (model.TryGetCastleAt(command.TargetX, command.TargetY, out _))
            {
                reason = "Cannot move onto a castle";
                return false;
            }

            if (model.IsOccupied(command.TargetX, command.TargetY))
            {
                reason = "Target cell is occupied";
                return false;
            }

            return true;
        }

        private static bool ValidateCreate(GameModel model, GameCommand command, out string reason)
        {
            reason = string.Empty;

            if (model.actionPointsRemaining < GameRules.CreateCost)
            {
                reason = "Not enough action points";
                return false;
            }

            if (model.TryGetCastleAt(command.TargetX, command.TargetY, out _))
            {
                reason = "Cannot create on a castle";
                return false;
            }

            if (model.IsOccupied(command.TargetX, command.TargetY))
            {
                reason = "Target cell is occupied";
                return false;
            }

            return true;
        }

        private static bool ValidateAttack(GameModel model, int actingFaction, GameCommand command, out string reason)
        {
            reason = string.Empty;

            if (model.actionPointsRemaining < GameRules.AttackCost)
            {
                reason = "Not enough action points";
                return false;
            }

            if (model.TryGetUnitAt(command.TargetX, command.TargetY, out int targetUnitIndex))
            {
                if (model.units[targetUnitIndex].factionId == actingFaction)
                {
                    reason = "Cannot attack your own unit";
                    return false;
                }

                return true;
            }

            if (model.TryGetCastleAt(command.TargetX, command.TargetY, out int targetCastleIndex))
            {
                if (model.castles[targetCastleIndex].factionId == actingFaction)
                {
                    reason = "Cannot attack your own castle";
                    return false;
                }

                return true;
            }

            reason = "No target at that cell";
            return false;
        }

        public static void Apply(GameModel model, int actingFaction, GameCommand command)
        {
            bool endsTurnImmediately = false;

            switch (command.Type)
            {
                case CommandType.Move:
                    ApplyMove(model, command);
                    model.actionPointsRemaining -= GameRules.MoveCost;
                    break;
                case CommandType.Create:
                    NetworkFactory.TrySpawnUnit(model, actingFaction, command.TargetX, command.TargetY);
                    model.actionPointsRemaining -= GameRules.CreateCost;
                    break;
                case CommandType.Attack:
                    ApplyAttack(model, command);
                    model.actionPointsRemaining -= GameRules.AttackCost;
                    endsTurnImmediately = true;
                    break;
            }

            if (model.winnerFaction != GameRules.NoWinner)
            {
                model.matchPhase = MatchPhase.Finished;
                return;
            }

            if (endsTurnImmediately || model.actionPointsRemaining <= 0 || command.Type == CommandType.EndTurn)
            {
                model.currentTurnFaction = model.currentTurnFaction == 0 ? 1 : 0;
                model.actionPointsRemaining = GameRules.ActionPointsPerTurn;
            }
        }

        private static void ApplyMove(GameModel model, GameCommand command)
        {
            UnitModel actor = model.units[command.ActorUnitId];
            actor.x = command.TargetX;
            actor.y = command.TargetY;
        }

        private static void ApplyAttack(GameModel model, GameCommand command)
        {
            UnitModel actor = model.units[command.ActorUnitId];
            int damage = GameRules.ComputeDamage(actor.hp, model);

            if (model.TryGetUnitAt(command.TargetX, command.TargetY, out int targetUnitIndex))
            {
                UnitModel target = model.units[targetUnitIndex];
                target.hp -= damage;

                if (target.hp <= 0)
                    NetworkFactory.KillUnit(target);

                return;
            }

            if (model.TryGetCastleAt(command.TargetX, command.TargetY, out int targetCastleIndex))
            {
                CastleModel castle = model.castles[targetCastleIndex];
                castle.hp -= damage;

                if (castle.hp <= 0)
                    model.winnerFaction = castle.factionId == 0 ? 1 : 0;
            }
        }
    }
}
