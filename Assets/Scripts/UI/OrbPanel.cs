using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using RPG.Combat;
using RPG.Gameplay;
using RPG.Prototype;
using RPG.Rules;

namespace RPG.UI
{
    /// Panel zaklinacza w walce: układanie 3 kul w kolejności (podgląd pasujących zaklęć) i przetasowanie kul.
    /// Układ zbudowany w edytorze (PrototypeUiBuilder.BuildOrbPanel).
    public class OrbPanel : MonoBehaviour
    {
        public static OrbPanel Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.panel != null && Instance.panel.activeSelf;

        public static readonly Color[] OrbColors =
        {
            new Color(0.95f, 0.32f, 0.22f, 1f),
            new Color(0.35f, 0.85f, 0.38f, 1f),
            new Color(0.35f, 0.55f, 1f, 1f)
        };
        private static readonly Color EmptySlot = new Color(1f, 1f, 1f, 0.12f);

        [SerializeField] private GameObject panel;
        [SerializeField] private Text titleText;
        /// Kule do wyboru (czerwona, zielona, niebieska) i ich liczniki.
        [SerializeField] private Button[] orbButtons = new Button[0];
        [SerializeField] private Text[] orbCounts = new Text[0];
        /// 3 miejsca w kolejności; klik w miejsce zdejmuje kulę.
        [SerializeField] private Button[] slotButtons = new Button[0];
        [SerializeField] private Image[] slotOrbs = new Image[0];
        [SerializeField] private Text matchText;
        [SerializeField] private Text spellsText;
        [SerializeField] private Button castButton;
        [SerializeField] private Button clearButton;
        /// Przetasowanie: oddaj 2 kule koloru „from”, weź 1 koloru „to”.
        [SerializeField] private Button[] fromButtons = new Button[0];
        [SerializeField] private Button[] toButtons = new Button[0];
        [SerializeField] private Text reshuffleText;
        [SerializeField] private Button reshuffleButton;
        [SerializeField] private Button closeButton;

        private readonly List<OrbColor> _sequence = new List<OrbColor>();
        private Unit _unit;
        private int _from;
        private int _to = 1;

        private void Awake()
        {
            Instance = this;
            for (int i = 0; i < orbButtons.Length; i++)
            {
                int color = i;
                orbButtons[i].onClick.AddListener(() => AddOrb((OrbColor)color));
            }
            for (int i = 0; i < slotButtons.Length; i++)
            {
                int slot = i;
                slotButtons[i].onClick.AddListener(() => RemoveAt(slot));
            }
            for (int i = 0; i < fromButtons.Length; i++)
            {
                int color = i;
                fromButtons[i].onClick.AddListener(() => { _from = color; Sfx.Play(SfxId.Click, 0.3f); Refresh(); });
            }
            for (int i = 0; i < toButtons.Length; i++)
            {
                int color = i;
                toButtons[i].onClick.AddListener(() => { _to = color; Sfx.Play(SfxId.Click, 0.3f); Refresh(); });
            }
            castButton.onClick.AddListener(Cast);
            clearButton.onClick.AddListener(() => { _sequence.Clear(); Refresh(); });
            reshuffleButton.onClick.AddListener(Reshuffle);
            closeButton.onClick.AddListener(Close);
            panel.SetActive(false);
        }

        public void Open(Unit unit, bool reshuffleFirst)
        {
            if (unit == null || unit.Stats == null || !unit.Stats.UsesOrbs) return;
            _unit = unit;
            _sequence.Clear();
            if (reshuffleFirst)
            {
                // Domyślnie oddaj kolor, którego jest najwięcej
                int[] orbs = unit.Stats.Orbs;
                _from = System.Array.IndexOf(orbs, orbs.Max());
                _to = (_from + 1) % Orbs.Count;
            }
            panel.SetActive(true);
            Sfx.Play(SfxId.Click, 0.4f);
            Refresh();
        }

        public void Close()
        {
            if (!panel.activeSelf) return;
            panel.SetActive(false);
            _sequence.Clear();
        }

        private void Update()
        {
            if (!panel.activeSelf) return;
            CombatManager cm = CombatManager.Instance;
            if (cm == null || !cm.IsPlayerTurn || cm.ActiveUnit != _unit)
            {
                Close();
                return;
            }
            if (UiInput.TakeEscape()) Close();
        }

        private int Available(OrbColor color) => _unit.Stats.Orbs[(int)color] - _sequence.Count(c => c == color);

        private void AddOrb(OrbColor color)
        {
            if (_sequence.Count >= Orbs.SequenceLength || Available(color) <= 0) return;
            _sequence.Add(color);
            Sfx.Play(SfxId.Click, 0.35f);
            Refresh();
        }

        private void RemoveAt(int slot)
        {
            if (slot >= _sequence.Count) return;
            _sequence.RemoveAt(slot);
            Sfx.Play(SfxId.Click, 0.3f);
            Refresh();
        }

        private void Cast()
        {
            CombatManager cm = CombatManager.Instance;
            if (cm == null || _sequence.Count != Orbs.SequenceLength) return;
            OrbColor[] sequence = _sequence.ToArray();
            if (cm.RequestOrbCast(sequence)) Close();
            else Refresh();
        }

        private void Reshuffle()
        {
            CombatManager cm = CombatManager.Instance;
            if (cm == null) return;
            if (cm.RequestReshuffle((OrbColor)_from, (OrbColor)_to))
            {
                _sequence.Clear();
                if (!cm.IsPlayerTurn || cm.ActiveUnit != _unit) Close();
                else Refresh();
            }
        }

        private void Refresh()
        {
            if (_unit == null) return;
            UnitStats s = _unit.Stats;
            int max = Orbs.MaxPerColor(s.Level);
            int actions = _unit.ActionsLeft;
            titleText.text = $"Kule: {s.Name}   <size=18><color=#a09a8c>akcje: {actions}</color></size>";

            for (int i = 0; i < orbButtons.Length; i++)
            {
                int left = Available((OrbColor)i);
                orbCounts[i].text = $"{left}/{max}";
                orbButtons[i].interactable = left > 0 && _sequence.Count < Orbs.SequenceLength;
            }

            for (int i = 0; i < slotOrbs.Length; i++)
            {
                bool filled = i < _sequence.Count;
                slotOrbs[i].color = filled ? OrbColors[(int)_sequence[i]] : EmptySlot;
            }

            bool full = _sequence.Count == Orbs.SequenceLength;
            if (!full)
            {
                int missing = Orbs.SequenceLength - _sequence.Count;
                matchText.text = $"<color=#a09a8c>Dołóż jeszcze {missing} {(missing == 1 ? "kulę" : "kule")}. Kolejność ma znaczenie.</color>";
            }
            else
            {
                List<OrbSpell> matches = Orbs.Matching(s, _sequence.ToArray());
                matchText.text = matches.Count == 0
                    ? "<color=#ff8a7a>Nic nie pasuje: splot pęknie (1k6 obrażeń w losowy cel w pobliżu).</color>"
                    : matches.Count == 1
                        ? $"Wyjdzie: <color=#f2cc73><b>{matches[0].Name}</b></color>"
                        : $"Pasuje kilka, gra wylosuje: <color=#f2cc73><b>{string.Join(", ", matches.Select(m => m.Name))}</b></color>";
            }
            castButton.interactable = full && actions >= Orbs.CastActions;

            var sb = new System.Text.StringBuilder();
            foreach (string id in s.KnownOrbSpells)
            {
                OrbSpell spell = Orbs.Get(id);
                if (spell == null) continue;
                bool fits = full && spell.Matches(_sequence.ToArray());
                string name = fits ? $"<color=#f2cc73><b>{spell.Name}</b></color>" : $"<b>{spell.Name}</b>";
                sb.Append($"{name}  <color=#a09a8c>({spell.Requirement})</color>\n");
                sb.Append($"<size=15>{spell.MakeAbility().Description}</size>\n");
            }
            spellsText.text = sb.ToString();

            for (int i = 0; i < fromButtons.Length; i++) Mark(fromButtons[i], i == _from);
            for (int i = 0; i < toButtons.Length; i++) Mark(toButtons[i], i == _to);
            bool canShuffle = _from != _to && s.Orbs[_from] >= 2 && actions >= Orbs.ReshuffleActions;
            reshuffleText.text = _from == _to
                ? "<color=#a09a8c>Wybierz dwa różne kolory.</color>"
                : $"Oddaj 2× {Orbs.Names[_from]}, weź 1× {Orbs.Names[_to]}  <color=#a09a8c>(1 akcja)</color>";
            reshuffleButton.interactable = canShuffle;
        }

        /// Wybrany kolor w przetasowaniu: pełny kolor i większa kula, pozostałe przygaszone.
        private static void Mark(Button button, bool selected)
        {
            button.transform.localScale = selected ? Vector3.one * 1.15f : Vector3.one * 0.85f;
            var image = button.targetGraphic as Image;
            if (image == null) return;
            Color c = image.color;
            c.a = selected ? 1f : 0.45f;
            image.color = c;
        }
    }
}
