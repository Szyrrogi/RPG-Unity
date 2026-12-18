using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using RPG.Prototype;

namespace RPG.UI
{
    /// Karta w pasku kolejności tur (jak w BG3): portret w ramce koloru drużyny, pasek HP pod spodem.
    /// Aktywna postać ma większą kartę, białą ramkę i trójkąt pod spodem.
    public class TurnCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private LivePortrait portrait;
        [SerializeField] private Image frame;
        [SerializeField] private Image hpFill;
        [SerializeField] private GameObject activeMarker;
        [SerializeField] private LayoutElement layout;

        public static readonly Vector2 NormalSize = new Vector2(74f, 96f);
        public static readonly Vector2 ActiveSize = new Vector2(96f, 124f);

        private Unit _unit;

        public void Set(Unit unit, bool active)
        {
            _unit = unit;
            portrait.Target = unit;

            Color team = unit.IsEnemy ? UiColors.Enemy : UiColors.Party;
            frame.color = active ? Color.white : team;
            hpFill.color = unit.IsEnemy ? UiColors.Hp : UiColors.HpParty;

            var s = unit.Stats;
            hpFill.rectTransform.anchorMax = new Vector2(s.MaxHp > 0 ? Mathf.Clamp01((float)Mathf.Max(0, s.Hp) / s.MaxHp) : 0f, 1f);
            activeMarker.SetActive(active);

            Vector2 size = active ? ActiveSize : NormalSize;
            layout.preferredWidth = size.x;
            layout.preferredHeight = size.y;
            layout.minWidth = size.x;
            layout.minHeight = size.y;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_unit == null || _unit.Stats == null) return;
            var s = _unit.Stats;
            string side = _unit.IsEnemy ? $"<color=#{UiColors.Hex(UiColors.Enemy)}>Wróg</color>" : $"<color=#{UiColors.Hex(UiColors.Party)}>Drużyna</color>";
            TooltipPanel.Show(this, s.Name, $"{side}   poziom {s.Level}\nHP {Mathf.Max(0, s.Hp)}/{s.MaxHp}   KP {s.Armor}   Inicjatywa {s.Initiative}");
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            TooltipPanel.Hide(this);
        }

        private void OnDisable()
        {
            TooltipPanel.Hide(this);
        }
    }
}
