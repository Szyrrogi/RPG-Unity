using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RPG.UI
{
    /// Podpowiedź przy kursorze (jak w BG3): tytuł w kolorze rzadkości, opis, cienka kolorowa belka u góry.
    /// Każde wywołanie ma "właściciela", więc schowanie jednej podpowiedzi nie gasi innej.
    public class TooltipPanel : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Image accent;

        public static TooltipPanel Instance { get; private set; }

        private object _owner;

        private void Awake()
        {
            Instance = this;
            panel.gameObject.SetActive(false);
        }

        public static void Show(object owner, string title, string body)
        {
            Show(owner, title, body, UiColors.Gold);
        }

        public static void Show(object owner, string title, string body, Color accentColor)
        {
            if (Instance == null) return;
            Instance.Open(owner, title, body, accentColor);
        }

        public static void Hide(object owner)
        {
            if (Instance == null) return;
            if (owner != null && !ReferenceEquals(Instance._owner, owner)) return;
            Instance._owner = null;
            Instance.panel.gameObject.SetActive(false);
        }

        private void Open(object owner, string title, string body, Color accentColor)
        {
            _owner = owner;
            titleText.text = title ?? "";
            titleText.gameObject.SetActive(!string.IsNullOrEmpty(title));
            bodyText.text = body ?? "";
            bodyText.gameObject.SetActive(!string.IsNullOrEmpty(body));
            accent.color = accentColor;
            panel.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            Position();
        }

        private void LateUpdate()
        {
            if (panel.gameObject.activeSelf) Position();
        }

        /// Prawo-góra od kursora; przy krawędzi ekranu przeskakuje na drugą stronę.
        private void Position()
        {
            if (Mouse.current == null) return;
            var parent = (RectTransform)panel.parent;
            Vector2 mouse = Mouse.current.position.ReadValue();
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, mouse, null, out Vector2 local)) return;

            Vector2 size = panel.rect.size;
            Rect area = parent.rect;
            Vector2 pos = local + new Vector2(22f, 22f);
            if (pos.x + size.x > area.xMax) pos.x = local.x - 22f - size.x;
            if (pos.y + size.y > area.yMax) pos.y = local.y - 22f - size.y;
            pos.x = Mathf.Clamp(pos.x, area.xMin, Mathf.Max(area.xMin, area.xMax - size.x));
            pos.y = Mathf.Clamp(pos.y, area.yMin, Mathf.Max(area.yMin, area.yMax - size.y));
            panel.anchoredPosition = pos;
        }
    }
}
