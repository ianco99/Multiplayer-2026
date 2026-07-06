using Game.Simulation;
using NetBanana.Reflection;

namespace Game.Model
{
    public sealed class UnitModel
    {
        [Net(1000)] public int factionId;
        [Net(1001)] public int hp;
        [Net(1002)] public int x;
        [Net(1003)] public int y;

        public UnitModel()
        {
            factionId = GameRules.InactiveFaction;
        }

        public bool IsAlive => factionId != GameRules.InactiveFaction && hp > 0;
    }
}
