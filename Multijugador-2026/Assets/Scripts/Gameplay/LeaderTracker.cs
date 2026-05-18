using UnityEngine;

namespace Gameplay
{
    public class LeaderTracker : MonoBehaviour
    {
        public static LeaderTracker Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
        }

        public int GetLeaderId()
        {
            if (RaceManager.Instance == null) return -1;
            return RaceManager.Instance.GetLeaderOwnerClientId();
        }
    }
}
