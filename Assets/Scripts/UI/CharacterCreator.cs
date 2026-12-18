using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using RPG.Gameplay;
using RPG.Rules;

namespace RPG.UI
{
    /// Ekran tworzenia bohatera: klasa, imię, cechy (start od 0, pula 10) i od razu umiejętności
    /// (3 punkty za każdy punkt cechy, umiejętność najwyżej tyle, ile jej cecha).
    /// Po zatwierdzeniu startuje nowa gra z drużyną: bohater + dwoje gotowych towarzyszy, dalej scenka wstępu.
    public class CharacterCreator : MonoBehaviour
    {
        [SerializeField] private InputField nameField;
        [SerializeField] private Button[] classButtons;
        [SerializeField] private Text classTitle;
        [SerializeField] private Text classDescription;
        [SerializeField] private Text[] traitValues;
        [SerializeField] private Button[] traitMinus;
        [SerializeField] private Button[] traitPlus;
        [SerializeField] private Text pointsText;
        [SerializeField] private Text[] skillGroupHeaders;
        [SerializeField] private Graphic[] skillRows;
        [SerializeField] private Text[] skillNames;
        [SerializeField] private Text[] skillValues;
        [SerializeField] private Button[] skillMinus;
        [SerializeField] private Button[] skillPlus;
        [SerializeField] private Text skillDescription;
        [SerializeField] private Text summaryText;
        [SerializeField] private Button suggestButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button startButton;
        [SerializeField] private Text warningText;

        private static readonly Color Selected = new Color(0.78f, 0.6f, 0.28f, 1f);
        private static readonly Color Normal = new Color(0.36f, 0.29f, 0.2f, 1f);
        private static readonly Color RowIdle = new Color(0f, 0f, 0f, 0.22f);
        private static readonly Color RowHover = new Color(0.78f, 0.6f, 0.28f, 0.22f);

        private int _classIndex;
        private readonly int[] _traits = new int[Traits.Count];
        /// Umiejętności po kolei (cecha po cesze), tak jak wiersze w panelu.
        private string[] _skillList;
        private int[] _skillTrait;
        private int[] _skills;

        private HeroClass Current => HeroClasses.All[_classIndex];
        private int Spent => _traits.Sum() - HeroClasses.MinTrait * Traits.Count;
        private int Left => HeroClasses.FreePoints - Spent;

        private void Awake()
        {
            _skillList = Traits.Skills.SelectMany(list => list).ToArray();
            _skillTrait = _skillList.Select(Traits.TraitOf).ToArray();
            _skills = new int[_skillList.Length];

            for (int i = 0; i < classButtons.Length; i++)
            {
                int index = i;
                classButtons[i].onClick.AddListener(() => SelectClass(index));
            }
            for (int i = 0; i < Traits.Count; i++)
            {
                int index = i;
                traitMinus[i].onClick.AddListener(() => ChangeTrait(index, -1));
                traitPlus[i].onClick.AddListener(() => ChangeTrait(index, +1));
            }
            for (int i = 0; i < _skillList.Length && i < skillPlus.Length; i++)
            {
                int index = i;
                skillMinus[i].onClick.AddListener(() => ChangeSkill(index, -1));
                skillPlus[i].onClick.AddListener(() => ChangeSkill(index, +1));
                AddHover(skillRows[i], index);
            }
            suggestButton.onClick.AddListener(ApplySuggested);
            resetButton.onClick.AddListener(ResetAll);
            startButton.onClick.AddListener(StartGame);
            nameField.onValueChanged.AddListener(_ => warningText.text = "");

            _classIndex = 0;
            ShowSkillDescription(-1);
            Refresh();
        }

        private void SelectClass(int index)
        {
            _classIndex = Mathf.Clamp(index, 0, HeroClasses.All.Length - 1);
            Sfx.Play(SfxId.Click, 0.4f);
            Refresh();
        }

        private void ApplySuggested()
        {
            int[] suggested = Current.SuggestedTraits;
            for (int i = 0; i < Traits.Count; i++) _traits[i] = suggested[i];
            for (int i = 0; i < _skills.Length; i++) _skills[i] = 0;
            warningText.text = "";
            Sfx.Play(SfxId.Click, 0.3f);
            Refresh();
        }

        private void ResetAll()
        {
            for (int i = 0; i < Traits.Count; i++) _traits[i] = HeroClasses.MinTrait;
            for (int i = 0; i < _skills.Length; i++) _skills[i] = 0;
            warningText.text = "";
            Sfx.Play(SfxId.Click, 0.3f);
            Refresh();
        }

        private void ChangeTrait(int trait, int delta)
        {
            int value = _traits[trait] + delta;
            if (value < HeroClasses.MinTrait || value > HeroClasses.MaxTrait) return;
            if (delta > 0 && Left <= 0) return;
            _traits[trait] = value;

            // Mniejsza cecha: umiejętności ponad nowy limit lub pulę wracają do puli
            if (delta < 0)
            {
                for (int i = 0; i < _skills.Length; i++)
                {
                    if (_skillTrait[i] == trait) _skills[i] = Mathf.Min(_skills[i], Traits.MaxSkillFor(value));
                }
                for (int i = _skills.Length - 1; i >= 0 && SkillPointsLeft(trait) < 0; i--)
                {
                    if (_skillTrait[i] != trait) continue;
                    int over = Mathf.Min(_skills[i], -SkillPointsLeft(trait));
                    _skills[i] -= over;
                }
            }

            warningText.text = "";
            Sfx.Play(SfxId.Click, 0.3f);
            Refresh();
        }

        private int SkillPointsLeft(int trait)
        {
            int spent = 0;
            for (int i = 0; i < _skills.Length; i++)
            {
                if (_skillTrait[i] == trait) spent += _skills[i];
            }
            return _traits[trait] * Traits.SkillPointsPerTrait - spent;
        }

        private bool CanRaiseSkill(int index) =>
            SkillPointsLeft(_skillTrait[index]) > 0 && _skills[index] < Traits.MaxSkillFor(_traits[_skillTrait[index]]);

        private void ChangeSkill(int index, int delta)
        {
            if (delta > 0 && !CanRaiseSkill(index)) return;
            if (delta < 0 && _skills[index] <= 0) return;
            _skills[index] += delta;
            ShowSkillDescription(index);
            Sfx.Play(SfxId.Click, 0.25f);
            Refresh();
        }

        private void AddHover(Graphic row, int index)
        {
            if (row == null) return;
            EventTrigger trigger = row.gameObject.GetComponent<EventTrigger>() ?? row.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => { row.color = RowHover; ShowSkillDescription(index); });
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => row.color = RowIdle);
            trigger.triggers.Add(enter);
            trigger.triggers.Add(exit);
        }

        private void ShowSkillDescription(int index)
        {
            if (skillDescription == null) return;
            if (index < 0)
            {
                skillDescription.text = "<color=#a89c88>Najedź na umiejętność, aby zobaczyć, co daje. Każdy punkt cechy to 3 punkty umiejętności " +
                                        "dla tej cechy, a jedna umiejętność może mieć najwyżej tyle, ile wynosi cecha.</color>";
                return;
            }
            skillDescription.text = $"<b>{_skillList[index]}</b> ({Traits.Names[_skillTrait[index]]})\n{Traits.DescriptionOf(_skillList[index])}";
        }

        private Dictionary<string, int> SkillMap()
        {
            var map = new Dictionary<string, int>();
            for (int i = 0; i < _skills.Length; i++)
            {
                if (_skills[i] > 0) map[_skillList[i]] = _skills[i];
            }
            return map;
        }

        private void Refresh()
        {
            for (int i = 0; i < classButtons.Length; i++)
            {
                var image = classButtons[i].targetGraphic as Image;
                if (image != null) image.color = i == _classIndex ? Selected : Normal;
            }

            classTitle.text = Current.Name;
            HeroClass cls = Current;
            string mastery = string.Join(", ", cls.Mastery.Select(m => $"{m.Key.ToLowerInvariant()} +{m.Value}"));
            string bonuses = string.Join(", ", cls.SkillBonuses.Select(b => $"{b} +{HeroClasses.ClassSkillBonus}"));
            Ability classAbility = cls.Abilities.Select(f => f()).FirstOrDefault(a => !a.IsSpell);
            string spells = cls.UsesOrbs
                ? string.Join(", ", cls.OrbSpells.Select(id => Orbs.Get(id)?.Name))
                : string.Join(", ", cls.Abilities.Select(f => f()).Where(a => a.IsSpell).Select(a => a.Name));
            int orbCount = Orbs.MaxPerColor(1);
            classDescription.text =
                $"<i><color=#c8b48a>{cls.Role}</color></i>\n{cls.Description}\n\n" +
                $"<color=#f2cc73>Opanowanie:</color> {mastery}\n" +
                $"<color=#f2cc73>Premie:</color> {bonuses}\n" +
                (classAbility != null ? $"<color=#f2cc73>{classAbility.Name}:</color> {classAbility.Description}" : "") +
                (cls.UsesOrbs ? $"\n<color=#f2cc73>Kule:</color> {orbCount} czerwonych, {orbCount} zielonych, {orbCount} niebieskich" : "") +
                (spells.Length > 0 ? $"\n<color=#f2cc73>{(cls.Id == "kaplan" ? "Modlitwy" : "Zaklęcia")}:</color> {spells}" : "");

            for (int i = 0; i < Traits.Count; i++)
            {
                traitValues[i].text = _traits[i].ToString();
                traitMinus[i].interactable = _traits[i] > HeroClasses.MinTrait;
                traitPlus[i].interactable = _traits[i] < HeroClasses.MaxTrait && Left > 0;
            }

            pointsText.text = Left > 0
                ? $"Do rozdania: <color=#f2cc73><b>{Left}</b></color> z {HeroClasses.FreePoints}"
                : "<color=#9fd39a>Wszystkie punkty cech rozdane</color>";

            for (int t = 0; t < Traits.Count && t < skillGroupHeaders.Length; t++)
            {
                int left = SkillPointsLeft(t);
                string points = _traits[t] == 0
                    ? "<color=#8a8070>(najpierw punkt cechy)</color>"
                    : left > 0 ? $"do rozdania <color=#f2cc73><b>{left}</b></color>" : "<color=#9fd39a>rozdane</color>";
                skillGroupHeaders[t].text = $"<b>{Traits.Names[t]}</b>  {points}";
            }

            for (int i = 0; i < _skills.Length && i < skillValues.Length; i++)
            {
                int max = Traits.MaxSkillFor(_traits[_skillTrait[i]]);
                skillValues[i].text = _skills[i].ToString();
                skillNames[i].color = _skills[i] > 0 ? UiColors.Gold : max > 0 ? UiColors.Text : UiColors.TextDim;
                bool classBonus = Current.SkillBonuses.Contains(_skillList[i]);
                skillNames[i].text = classBonus ? $"{_skillList[i]}  <color=#7fe07f>+{HeroClasses.ClassSkillBonus} z klasy</color>" : _skillList[i];
                skillMinus[i].interactable = _skills[i] > 0;
                skillPlus[i].interactable = CanRaiseSkill(i);
            }

            UnitStats preview = HeroClasses.CreateHero(nameField.text, Current, _traits, SkillMap());
            Weapon weapon = preview.Weapon;
            string ranged = preview.RangedWeapon != null ? $", {preview.RangedWeapon.Name} (zasięg {preview.RangedWeapon.Range})" : "";
            string abilities = preview.Abilities.Count > 0 ? string.Join(", ", preview.Abilities.Select(a => a.Name)) : "brak";
            string masteryLine = $"Opanowanie: {weapon.Name} +{preview.MasteryFor(weapon)}" +
                                 (preview.RangedWeapon != null ? $", {preview.RangedWeapon.Name} +{preview.MasteryFor(preview.RangedWeapon)}" : "");
            int skillPointsLeft = preview.SkillPoints.Sum();

            summaryText.text =
                $"<b>{Current.Name}</b>\n\n" +
                $"Zdrowie: <b>{preview.MaxHp}</b>" + (preview.MaxMana > 0 ? $"    Mana: <b>{preview.MaxMana}</b>" : "") + "\n" +
                $"KP: <b>{preview.Armor}</b>    Unik: <b>{preview.DodgePct}%</b>\n" +
                $"Kryt: <b>{preview.CritPct}%</b>    Inicjatywa: <b>{preview.Initiative}</b>\n" +
                $"Ruch: <b>{preview.MoveRange}</b> pól\n" +
                $"Broń: {weapon.Name}{ranged}\n" +
                $"Pancerz: {preview.ArmorName}\n" +
                masteryLine + "\n" +
                $"Zdolności: {abilities}" +
                (skillPointsLeft > 0
                    ? $"\n\n<color=#c8c0b0>Nierozdane punkty umiejętności: <b>{skillPointsLeft}</b> (można później).</color>"
                    : "");
        }

        private void StartGame()
        {
            if (Left > 0)
            {
                warningText.text = $"Rozdaj wszystkie punkty cech (zostało {Left}).";
                Sfx.Play(SfxId.Error, 0.5f);
                return;
            }

            UnitStats hero = HeroClasses.CreateHero(nameField.text, Current, _traits, SkillMap());
            GameFlow.NewGame(HeroClasses.StartingParty(hero));
            Sfx.Play(SfxId.Click, 0.6f);
            GameFlow.LoadScene(GameFlow.ComicScene);
        }
    }
}
