using UnityEngine;
using UnityEngine.UI;
using RPG.Combat;

namespace RPG.UI
{
    /// Nazwa obiektu pod kursorem u góry ekranu, między ozdobnikami (jak w BG3), z paskiem HP dla postaci.
    /// CursorController ustawia go co klatkę.
    public class HoverBanner : MonoBehaviour
    {
        [SerializeField] private RectTransform root;
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private GameObject hpBar;
        [SerializeField] private Image hpFill;
        [SerializeField] private Text hpText;

        private static HoverBanner _instance;

        private void Awake()
        {
            _instance = this;
            root.gameObject.SetActive(false);
        }

        public static void Set(string title, string subtitle, Color titleColor, int hp, int maxHp)
        {
            if (_instance == null) return;
            _instance.Apply(title, subtitle, titleColor, hp, maxHp);
        }

        public static void Clear()
        {
            if (_instance == null || !_instance.root.gameObject.activeSelf) return;
            _instance.root.gameObject.SetActive(false);
        }

        private void Apply(string title, string subtitle, Color titleColor, int hp, int maxHp)
        {
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            titleText.text = title;
            titleText.color = titleColor;
            subtitleText.text = subtitle ?? "";

            bool showHp = maxHp > 0;
            if (hpBar.activeSelf != showHp) hpBar.SetActive(showHp);
            if (showHp)
            {
                hpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)Mathf.Max(0, hp) / maxHp), 1f);
                hpText.text = $"{Mathf.Max(0, hp)}/{maxHp}";
            }
        }

        private void LateUpdate()
        {
            // W walce baner schodzi pod pasek kolejności tur
            bool combat = CombatManager.Instance != null && CombatManager.Instance.InCombat;
            float y = combat ? -168f : -26f;
            Vector2 pos = root.anchoredPosition;
            if (!Mathf.Approximately(pos.y, y)) root.anchoredPosition = new Vector2(pos.x, y);
        }
    }
}
