using UnityEngine;
using UnityEngine.UI;
using RPG.Combat;

namespace RPG.Prototype
{
    /// Pasek nad postacią: HP (kolor wg stanu), mana (dla czarujących), liczby HP i KP.
    /// Widoczny w walce albo gdy postać jest ranna.
    public class UnitHealthBar : MonoBehaviour
    {
        private Unit _unit;
        private Canvas _canvas;
        private Image _fill;
        private Image _mana;
        private Text _text;

        public static void Attach(Unit unit)
        {
            if (unit.GetComponentInChildren<UnitHealthBar>() != null) return;

            var go = new GameObject("PasekZdrowia", typeof(RectTransform));
            go.transform.SetParent(unit.transform, false);
            go.AddComponent<UnitHealthBar>().Build(unit);
        }

        private void Build(Unit unit)
        {
            _unit = unit;

            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)transform).sizeDelta = new Vector2(120f, 24f);

            Image background = CreateImage("Tlo", transform, new Color(0f, 0f, 0f, 0.75f));
            Stretch(background.rectTransform, 0f, 0f);
            _fill = CreateImage("Hp", transform, new Color(0.3f, 0.8f, 0.3f, 1f));
            Stretch(_fill.rectTransform, 4f, 0f);
            _mana = CreateImage("Mana", transform, new Color(0.35f, 0.55f, 1f, 1f));
            Stretch(_mana.rectTransform, 0f, 20f);

            var textGo = new GameObject("Tekst", typeof(RectTransform));
            textGo.transform.SetParent(transform, false);
            _text = textGo.AddComponent<Text>();
            _text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _text.fontSize = 16;
            _text.alignment = TextAnchor.MiddleCenter;
            _text.color = Color.white;
            _text.raycastTarget = false;
            Stretch(_text.rectTransform, 4f, 0f);
        }

        private void LateUpdate()
        {
            if (_unit == null || _unit.Stats == null) return;

            var stats = _unit.Stats;
            bool inCombat = CombatManager.Instance != null && CombatManager.Instance.InCombat;
            bool show = stats.IsAlive && (inCombat || stats.Hp < stats.MaxHp);
            _canvas.enabled = show;
            if (!show) return;

            // Pozycja nad głową (z granic sprite'a ciała) i skala niezależna od skali postaci
            Transform parent = _unit.transform;
            SpriteRenderer body = _unit.Body;
            float top = body != null && body.sprite != null ? body.bounds.max.y : parent.position.y + 1f;
            transform.position = new Vector3(parent.position.x, top + 0.14f, parent.position.z);
            float scale = Mathf.Abs(parent.lossyScale.x) > 0.0001f ? 0.0085f / Mathf.Abs(parent.lossyScale.x) : 0.0085f;
            transform.localScale = new Vector3(scale, scale, 1f);

            float ratio = stats.MaxHp > 0 ? (float)Mathf.Max(0, stats.Hp) / stats.MaxHp : 0f;
            _fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            _fill.color = _unit.IsEnemy ? new Color(0.85f, 0.25f, 0.2f, 1f)
                : ratio > 0.5f ? new Color(0.3f, 0.8f, 0.3f, 1f)
                : ratio > 0.25f ? new Color(0.9f, 0.75f, 0.2f, 1f)
                : new Color(0.85f, 0.25f, 0.2f, 1f);

            bool caster = stats.MaxMana > 0;
            _mana.enabled = caster;
            if (caster) _mana.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)stats.Mana / stats.MaxMana), 1f);

            _text.text = $"{Mathf.Max(0, stats.Hp)}/{stats.MaxHp}  KP {stats.Armor}";
            if (body != null) _canvas.sortingOrder = body.sortingOrder + 5;
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// Rozciąga element na cały pasek z odstępem od dołu (`bottom`) i od góry (`top`).
        private static void Stretch(RectTransform rt, float bottom, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(0f, bottom);
            rt.offsetMax = new Vector2(0f, -top);
        }
    }
}
