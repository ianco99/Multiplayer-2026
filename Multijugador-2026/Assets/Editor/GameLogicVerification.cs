using Game.Model;
using Game.Simulation;
using UnityEditor;
using UnityEngine;

public static class GameLogicVerification
{
    [MenuItem("Tools/4X Game/Run Logic Smoke Test")]
    public static void RunSmokeTest()
    {
        int failures = 0;

        failures += VerifyInitialSetup();
        failures += VerifyDeterminismAcrossTwoModels();
        failures += VerifyMoveCommand();
        failures += VerifyCreateCommand();
        failures += VerifyAttackAndTurnAdvance();
        failures += VerifyWrongTurnRejected();
        failures += VerifyCastleDestructionDeclaresWinner();
        failures += VerifyDamageFormulaBounds();

        if (failures == 0)
            Debug.Log("GameLogicVerification: ALL CHECKS PASSED");
        else
            Debug.LogError("GameLogicVerification: " + failures + " CHECK(S) FAILED");
    }

    private static int Check(bool condition, string message)
    {
        if (condition)
            return 0;

        Debug.LogError("FAILED: " + message);
        return 1;
    }

    private static int VerifyInitialSetup()
    {
        int failures = 0;
        GameModel model = new GameModel();
        MatchSetup.Run(model, 12345L);

        failures += Check(model.castles[0].x == 0 && model.castles[0].y == 0, "Castle 0 at origin");
        failures += Check(model.castles[1].x == GameRules.MapSize - 1 && model.castles[1].y == GameRules.MapSize - 1, "Castle 1 at far corner");
        failures += Check(model.castles[0].hp == GameRules.CastleHp, "Castle 0 full hp");
        failures += Check(model.castles[1].hp == GameRules.CastleHp, "Castle 1 full hp");
        failures += Check(model.matchPhase == MatchPhase.InProgress, "Match in progress after setup");
        failures += Check(model.currentTurnFaction == 0, "Faction 0 starts the match");
        failures += Check(model.actionPointsRemaining == GameRules.ActionPointsPerTurn, "Full AP at match start");

        int faction0Count = 0;
        int faction1Count = 0;

        for (int i = 0; i < model.units.Length; i++)
        {
            UnitModel unit = model.units[i];

            if (!unit.IsAlive)
                continue;

            if (unit.factionId == 0)
                faction0Count++;
            else if (unit.factionId == 1)
                faction1Count++;

            int castleX = unit.factionId == 0 ? model.castles[0].x : model.castles[1].x;
            int castleY = unit.factionId == 0 ? model.castles[0].y : model.castles[1].y;

            failures += Check(GridMath.ChebyshevDistance(unit.x, unit.y, castleX, castleY) <= GameRules.SpawnRadius, "Unit within spawn radius");
            failures += Check(GridMath.IsInsideMap(unit.x, unit.y), "Unit inside map");
            failures += Check(unit.hp == GameRules.UnitHp, "Unit spawned at full hp");
            failures += Check(!model.TryGetCastleAt(unit.x, unit.y, out _), "Unit not placed on a castle tile");
        }

        failures += Check(faction0Count == GameRules.UnitsPerFaction, "Faction 0 has " + GameRules.UnitsPerFaction + " units, got " + faction0Count);
        failures += Check(faction1Count == GameRules.UnitsPerFaction, "Faction 1 has " + GameRules.UnitsPerFaction + " units, got " + faction1Count);

        return failures;
    }

    private static int VerifyDeterminismAcrossTwoModels()
    {
        int failures = 0;

        GameModel modelA = new GameModel();
        MatchSetup.Run(modelA, 999888777L);

        GameModel modelB = new GameModel();
        MatchSetup.Run(modelB, 999888777L);

        for (int i = 0; i < modelA.units.Length; i++)
        {
            failures += Check(modelA.units[i].factionId == modelB.units[i].factionId, "Determinism: unit " + i + " factionId matches");
            failures += Check(modelA.units[i].x == modelB.units[i].x, "Determinism: unit " + i + " x matches");
            failures += Check(modelA.units[i].y == modelB.units[i].y, "Determinism: unit " + i + " y matches");
        }

        failures += Check(modelA.rngState == modelB.rngState, "Determinism: rng state matches after identical setup");

        return failures;
    }

    private static int FindFirstAliveUnit(GameModel model, int factionId)
    {
        for (int i = 0; i < model.units.Length; i++)
        {
            if (model.units[i].IsAlive && model.units[i].factionId == factionId)
                return i;
        }

        return -1;
    }

    private static int VerifyMoveCommand()
    {
        int failures = 0;
        GameModel model = new GameModel();
        MatchSetup.Run(model, 42L);

        int unitSlot = FindFirstAliveUnit(model, 0);
        UnitModel unit = model.units[unitSlot];

        int targetX = unit.x;
        int targetY = unit.y;
        bool foundFreeAdjacent = FindFreeAdjacentCell(model, unit.x, unit.y, ref targetX, ref targetY);

        failures += Check(foundFreeAdjacent, "Found a free adjacent cell to move into");

        if (!foundFreeAdjacent)
            return failures;

        int apBefore = model.actionPointsRemaining;
        GameCommand moveCommand = GameCommand.MoveCommand(unitSlot, targetX, targetY);

        failures += Check(CommandController.TryValidate(model, 0, moveCommand, out string reason), "Move command validates: " + reason);

        CommandController.Apply(model, 0, moveCommand);

        failures += Check(model.units[unitSlot].x == targetX && model.units[unitSlot].y == targetY, "Unit moved to target cell");
        failures += Check(model.actionPointsRemaining == apBefore - GameRules.MoveCost, "AP deducted by move cost");
        failures += Check(model.currentTurnFaction == 0, "Turn stays with faction 0 after a move (AP remaining)");

        return failures;
    }

    private static bool FindFreeAdjacentCell(GameModel model, int x, int y, ref int outX, ref int outY)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0)
                    continue;

                int nx = x + dx;
                int ny = y + dy;

                if (!GridMath.IsInsideMap(nx, ny))
                    continue;

                if (model.IsOccupied(nx, ny))
                    continue;

                outX = nx;
                outY = ny;
                return true;
            }
        }

        return false;
    }

    private static int VerifyCreateCommand()
    {
        int failures = 0;
        GameModel model = new GameModel();
        MatchSetup.Run(model, 7L);

        int unitSlot = FindFirstAliveUnit(model, 0);
        UnitModel unit = model.units[unitSlot];

        int targetX = unit.x;
        int targetY = unit.y;
        bool foundFreeAdjacent = FindFreeAdjacentCell(model, unit.x, unit.y, ref targetX, ref targetY);

        failures += Check(foundFreeAdjacent, "Found a free adjacent cell to create into");

        if (!foundFreeAdjacent)
            return failures;

        int apBefore = model.actionPointsRemaining;
        GameCommand createCommand = GameCommand.CreateCommand(unitSlot, targetX, targetY);

        failures += Check(CommandController.TryValidate(model, 0, createCommand, out string reason), "Create command validates: " + reason);

        CommandController.Apply(model, 0, createCommand);

        failures += Check(model.TryGetUnitAt(targetX, targetY, out int newSlot), "New unit exists at target cell");
        failures += Check(newSlot >= 0 && model.units[newSlot].factionId == 0, "New unit belongs to faction 0");
        failures += Check(model.actionPointsRemaining == apBefore - GameRules.CreateCost, "AP deducted by create cost");

        return failures;
    }

    private static int VerifyAttackAndTurnAdvance()
    {
        int failures = 0;
        GameModel model = new GameModel();
        MatchSetup.Run(model, 55L);

        int attackerSlot = FindFirstAliveUnit(model, 0);
        UnitModel attacker = model.units[attackerSlot];

        int enemySlot = -1;

        for (int i = 0; i < model.units.Length; i++)
        {
            UnitModel candidate = model.units[i];

            if (candidate.IsAlive && candidate.factionId == 1)
            {
                candidate.x = attacker.x + 1;
                candidate.y = attacker.y;
                enemySlot = i;
                break;
            }
        }

        failures += Check(enemySlot >= 0, "Found an enemy unit to reposition next to the attacker");

        if (enemySlot < 0)
            return failures;

        UnitModel defender = model.units[enemySlot];
        int defenderHpBefore = defender.hp;

        GameCommand attackCommand = GameCommand.AttackCommand(attackerSlot, defender.x, defender.y);

        failures += Check(CommandController.TryValidate(model, 0, attackCommand, out string reason), "Attack command validates: " + reason);

        CommandController.Apply(model, 0, attackCommand);

        failures += Check(model.units[enemySlot].hp < defenderHpBefore || !model.units[enemySlot].IsAlive, "Defender took damage or died");
        failures += Check(model.currentTurnFaction == 1, "Turn passes to faction 1 immediately after an attack");
        failures += Check(model.actionPointsRemaining == GameRules.ActionPointsPerTurn, "AP resets to full for the new turn");

        return failures;
    }

    private static int VerifyWrongTurnRejected()
    {
        int failures = 0;
        GameModel model = new GameModel();
        MatchSetup.Run(model, 3L);

        int enemyUnitSlot = FindFirstAliveUnit(model, 1);
        GameCommand command = GameCommand.MoveCommand(enemyUnitSlot, model.units[enemyUnitSlot].x, model.units[enemyUnitSlot].y);

        bool validated = CommandController.TryValidate(model, 1, command, out string reason);

        failures += Check(!validated, "Faction 1 cannot act on faction 0's turn");
        failures += Check(reason == "Not your turn", "Rejection reason is 'Not your turn', got '" + reason + "'");

        return failures;
    }

    private static int VerifyCastleDestructionDeclaresWinner()
    {
        int failures = 0;
        GameModel model = new GameModel();
        MatchSetup.Run(model, 8L);

        int attackerSlot = FindFirstAliveUnit(model, 0);
        UnitModel attacker = model.units[attackerSlot];
        attacker.x = model.castles[1].x - 1;
        attacker.y = model.castles[1].y;
        model.castles[1].hp = 1;

        model.currentTurnFaction = 0;
        model.actionPointsRemaining = GameRules.ActionPointsPerTurn;

        GameCommand attackCommand = GameCommand.AttackCommand(attackerSlot, model.castles[1].x, model.castles[1].y);

        failures += Check(CommandController.TryValidate(model, 0, attackCommand, out string reason), "Finishing attack validates: " + reason);

        CommandController.Apply(model, 0, attackCommand);

        failures += Check(model.castles[1].hp <= 0, "Castle 1 destroyed");
        failures += Check(model.winnerFaction == 0, "Faction 0 declared winner, got " + model.winnerFaction);
        failures += Check(model.matchPhase == MatchPhase.Finished, "Match phase is Finished");

        return failures;
    }

    private static int VerifyDamageFormulaBounds()
    {
        int failures = 0;
        GameModel model = new GameModel();
        MatchSetup.Run(model, 100L);

        for (int i = 0; i < 200; i++)
        {
            int damage = GameRules.ComputeDamage(GameRules.UnitHp, model);
            failures += Check(damage >= 30 && damage <= 37, "Damage for a full-hp unit within [30,37], got " + damage);
        }

        return failures;
    }
}
