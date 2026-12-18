using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using RPG.Prototype;

namespace RPG.UI
{
    /// Portret członka drużyny z lewej strony ekranu (jak w BG3): popiersie, ramka (złota = wybrany),
    /// HP liczbowo i paskiem, poziom, ikony stanów. Klik = wybór (i sterowanie tą postacią), podwójny klik = ekwipunek.
    /// Po awansie miga wykrzyknik (klik: karta postaci z plusami). Na portret można upuścić przeciągany przedmiot.
    public class PortraitCard : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IDropHandler
    {
        [SerializeField] private LivePortrait portrait;
        [SerializeField] private Image frame;
        [SerializeField] private Image hpFill;
        [SerializeField] private Text hpText;
        [SerializeField] private Text levelText;
        [SerializeField] private Text conditionText;
        [SerializeField] private GameObject turnMarker;
        [SerializeField] private Button levelUpButton;

        public Unit Unit { get; private set; }

        /// (jednostka, liczba kliknięć)
        public Action<Unit, int> Clicked;

        /// Klik na wykrzyknik awansu.
        public Action<Unit> LevelUpClicked;

        private bool _hover;

        private void Awake()
        {
            levelUpButton.onClick.AddListener(() => LevelUpClicked?.Invoke(Unit));
            levelUpButton.gameObject.SetActive(false);
        }

        public void Bind(Unit unit)
        {
            Unit = unit;
            portrait.Target = unit;
        }

        public void Refresh(bool selected, bool hasTurn)
        {
            if (Unit == null || Unit.Stats == null) return;
            var s = Unit.Stats;
            int hp = Mathf.Max(0, s.Hp);

            hpFill.rectTransform.anchorMax = new Vector2(s.MaxHp > 0 ? Mathf.Clamp01((float)hp / s.MaxHp) : 0f, 1f);
            hpText.text = $"{hp}/{s.MaxHp}";
            levelText.text = s.Level.ToString();

            var conditions = s.Conditions();
            conditionText.text = conditions.Count > 0 ? string.Join("\n", conditions) : "";

            Color frameColor = hasTurn ? Color.white : selected ? UiColors.Gold : new Color(0.32f, 0.27f, 0.2f, 1f);
            if (_hover && !selected && !hasTurn) frameColor = UiColors.GoldDim;
            frame.color = frameColor;
            if (turnMarker.activeSelf != hasTurn) turnMarker.SetActive(hasTurn);

            bool levelUp = s.HasUnspentPoints;
            if (levelUpButton.gameObject.activeSelf != levelUp) levelUpButton.gameObject.SetActive(levelUp);
            if (levelUp)
            {
                float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f);
                levelUpButton.transform.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            Clicked?.Invoke(Unit, eventData.clickCount);
        }

        public void OnDrop(PointerEventData eventData)
        {
            ItemSlotView source = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<ItemSlotView>() : null;
            if (source != null) source.DropOnUnit(Unit);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hover = true;
            if (Unit == null || Unit.Stats == null || DragGhost.Source != null) return;
            var s = Unit.Stats;
            string levelUp = s.HasUnspentPoints ? "\n\n<color=#f2cc73><b>Awans!</b> Kliknij wykrzyknik, aby rozdać punkty.</color>" : "";
            TooltipPanel.Show(this, s.Name,
                $"<color=#a09a8c>{s.Race} {s.ClassName}, poziom {s.Level}</color>\n\nHP {Mathf.Max(0, s.Hp)}/{s.MaxHp}   KP {s.Armor}" +
                (s.MaxMana > 0 ? $"   Mana {s.Mana}/{s.MaxMana}" : "") + levelUp +
                "\n\n<color=#a09a8c>Klik: steruj tą postacią   Podwójny klik: ekwipunek</color>");
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hover = false;
            TooltipPanel.Hide(this);
        }

        private void OnDisable()
        {
            _hover = false;
            TooltipPanel.Hide(this);
        }
    }
}
