using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RPG.Combat;

namespace RPG.UI
{
    /// Dziennik zdarzeń (prawy dół, jak w BG3): rzuty, obrażenia, łup. Poza walką wygasa po kilku sekundach.
    public class GameLog : MonoBehaviour
    {
        [SerializeField] private Text logText;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private int maxLines = 9;

        private const float VisibleSeconds = 7f;

        private static GameLog _instance;
        private readonly List<string> _lines = new List<string>();
        private float _lastTime = -100f;

        private void Awake()
        {
            _instance = this;
            logText.text = "";
            group.alpha = 0f;
        }

        public static void Add(string line)
        {
            if (_instance == null || string.IsNullOrEmpty(line)) return;
            _instance._lines.Add(line);
            while (_instance._lines.Count > _instance.maxLines) _instance._lines.RemoveAt(0);
            _instance.logText.text = string.Join("\n", _instance._lines);
            _instance._lastTime = Time.unscaledTime;
        }

        private void Update()
        {
            bool combat = CombatManager.Instance != null && CombatManager.Instance.InCombat;
            float age = Time.unscaledTime - _lastTime;
            float target = combat || age < VisibleSeconds ? 1f : Mathf.Clamp01(1f - (age - VisibleSeconds) / 1.5f);
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * 4f);
        }
    }
}
