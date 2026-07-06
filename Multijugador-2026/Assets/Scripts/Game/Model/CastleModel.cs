using NetBanana.Reflection;

namespace Game.Model
{
    public sealed class CastleModel
    {
        [Net(2000)] public int factionId;
        [Net(2001)] public int hp;
        [Net(2002)] public int x;
        [Net(2003)] public int y;

        public bool IsDestroyed => hp <= 0;
    }
}
