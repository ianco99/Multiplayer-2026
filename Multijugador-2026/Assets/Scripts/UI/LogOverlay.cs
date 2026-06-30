using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    public class LogOverlay : MonoBehaviour
    {
        private readonly Queue<string> _lines = new Queue<string>();
        private const int MaxLines = 20;
        private GUIStyle _style;

        private void Awake()
        {
            Application.logMessageReceivedThreaded += HandleLog;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            Application.logMessageReceivedThreaded -= HandleLog;
        }

        private void HandleLog(string condition, string stackTrace, LogType type)
        {
            lock (_lines)
            {
                _lines.Enqueue($"[{type}] {condition}");
                while (_lines.Count > MaxLines) _lines.Dequeue();
            }
        }

        private void OnGUI()
        {
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label);
                _style.fontSize = 14;
                _style.normal.textColor = Color.white;
                _style.richText = false;
            }

            GUI.Box(new Rect(400, 5, 300, MaxLines * 8 + 10), GUIContent.none);

            lock (_lines)
            {
                int y = 8;
                foreach (string line in _lines)
                {
                    GUI.Label(new Rect(405, y, 290, 20), line, _style);
                    y += 18;
                }
            }
        }
    }
}
