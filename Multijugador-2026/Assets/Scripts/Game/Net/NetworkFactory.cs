using Game.Model;
using Game.Simulation;

namespace Game.Net
{
    public static class NetworkFactory
    {
        public static bool TrySpawnUnit(GameModel model, int factionId, int x, int y)
        {
            for (int i = 0; i < model.units.Length; i++)
            {
                UnitModel slot = model.units[i];

                if (slot.factionId == GameRules.InactiveFaction)
                {
                    slot.factionId = factionId;
                    slot.hp = GameRules.UnitHp;
                    slot.x = x;
                    slot.y = y;
                    return true;
                }
            }

            return false;
        }

        public static void KillUnit(UnitModel unit)
        {
            unit.factionId = GameRules.InactiveFaction;
            unit.hp = 0;
        }
    }
}
