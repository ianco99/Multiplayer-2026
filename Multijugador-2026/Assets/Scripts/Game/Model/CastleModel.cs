using System;
using NetBanana.Reflection;
using TMPro;
using UnityEngine;

namespace Game.Model
{
    public sealed class CastleModel : MonoBehaviour, IPlaceable
    {
        [SerializeField] private TextMeshProUGUI hpText;
        [Net(2000)] public int factionId;
        [Net(2001)] public int hp;
        [Net(2002)] public int x;
        [Net(2003)] public int y;

        public int ownerId;
        public bool IsDestroyed => hp <= 0;

        private void Update()
        {
            hpText.text = hp.ToString();
        }

        public void SetUpNetwork(int ownerClientId)
        {
            ownerId = ownerClientId;
        }

        public int GetX()
        {
            return x;
        }

        public int GetY()
        {
            return y;
        }

        public void SetX(int x)
        {
            this.x = x;
        }

        public void SetY(int y)
        {
            this.y = y;
        }
    }
}
