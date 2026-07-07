using NetBanana.Reflection;
using UnityEngine;

namespace Game.Model
{
    public sealed class CastleModel : MonoBehaviour
    {
        [Net(2000)] public int factionId;
        [Net(2001)] public int hp;
        [Net(2002)] public int x;
        [Net(2003)] public int y;

        public bool IsDestroyed => hp <= 0;
    }
}
