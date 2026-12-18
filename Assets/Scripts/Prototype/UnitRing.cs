using UnityEngine;
using RPG.Combat;
using RPG.Gameplay;

namespace RPG.Prototype
{
    /// Pierścień pod postacią jak w BG3: niebieski pod drużyną (jaśniejszy pod wybraną postacią),
    /// czerwony pod wrogami w walce, złoty pod postacią, która ma turę.
    public class UnitRing : MonoBehaviour
    {
        private static Sprite _sprite;

        private Unit _unit;
        private SpriteRenderer _ring;

        private void Start()
        {
            _unit = GetComponent<Unit>();
            if (_sprite == null) _sprite = UiArt.WorldRing();

            var go = new GameObject("Pierscien");
            go.transform.SetParent(transform, false);
            go.AddComponent<NoDepthSort>();
            _ring = go.AddComponent<SpriteRenderer>();
            _ring.sprite = _sprite;
            _ring.sortingOrder = -8200;
        }

        private void LateUpdate()
        {
            if (_unit == null || _ring == null || _unit.Stats == null) return;

            // Stała wielkość w świecie niezależnie od skali postaci (kafelek ma 1 x 0.5 jednostki)
            float parentScale = Mathf.Abs(transform.lossyScale.x) > 0.0001f ? Mathf.Abs(transform.lossyScale.x) : 1f;
            _ring.transform.localScale = Vector3.one * (0.8f / parentScale);

            CombatManager combat = CombatManager.Instance;
            bool inCombat = combat != null && combat.InCombat;
            Color color;

            if (!_unit.Stats.IsAlive)
            {
                color = new Color(0f, 0f, 0f, 0f);
            }
            else if (inCombat && combat.ActiveUnit == _unit)
            {
                color = new Color(1f, 0.82f, 0.3f, 0.95f);
            }
            else if (_unit.IsEnemy)
            {
                color = inCombat ? new Color(1f, 0.25f, 0.2f, 0.85f) : new Color(1f, 0.25f, 0.2f, 0f);
            }
            else
            {
                bool selected = Selection.Current == _unit;
                color = selected ? new Color(0.45f, 0.85f, 1f, 0.95f) : new Color(0.35f, 0.7f, 1f, 0.45f);
            }

            float pulse = inCombat && combat.ActiveUnit == _unit ? 0.85f + Mathf.Sin(Time.time * 5f) * 0.15f : 1f;
            color.a *= pulse;
            _ring.color = color;
        }
    }
}
