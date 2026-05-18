using System.Collections.Generic;
using UnityEngine;

namespace Gameplay
{
    public class RaceHud : MonoBehaviour
    {
        public static RaceHud Instance { get; private set; }

        private Dictionary<int, int> _lapsByCarId = new Dictionary<int, int>();
        private int _myCarNetworkId = -1;
        private string _winnerText = "";
        private bool _raceOver = false;

        private void Awake()
        {
            Instance = this;
        }

        public void SetMyCarNetworkId(int networkId)
        {
            _myCarNetworkId = networkId;
        }

        public void OnLapCompleted(int carNetworkId, int lapCount)
        {
            _lapsByCarId[carNetworkId] = lapCount;
        }

        public void OnRaceFinished(int winnerCarNetworkId)
        {
            _raceOver = true;
            _winnerText = winnerCarNetworkId == _myCarNetworkId ? "YOU WIN!" : "OPPONENT WINS";
        }

        private void OnGUI()
        {
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.fontSize = 24;
            style.normal.textColor = Color.white;

            float y = 10f;
            foreach (KeyValuePair<int, int> kv in _lapsByCarId)
            {
                string label = kv.Key == _myCarNetworkId
                    ? $"My laps: {kv.Value}/3"
                    : $"Opponent laps: {kv.Value}/3";
                GUI.Label(new Rect(10, y, 300, 30), label, style);
                y += 35f;
            }

            if (_raceOver)
            {
                GUIStyle winStyle = new GUIStyle(GUI.skin.label);
                winStyle.fontSize = 48;
                winStyle.normal.textColor = Color.yellow;
                winStyle.alignment = TextAnchor.MiddleCenter;
                GUI.Label(new Rect(Screen.width / 2f - 200f, Screen.height / 2f - 50f, 400f, 100f), _winnerText, winStyle);
            }
        }
    }
}
