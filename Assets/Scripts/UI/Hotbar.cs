using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using RPG.Combat;
using RPG.Dialogue;
using RPG.Gameplay;
using RPG.Prototype;
using RPG.Rules;

namespace RPG.UI
{
    /// Dolny pasek jak w BG3: okrągły portret wybranej postaci z HP, sloty broni wręcz i dystansowej z premią,
    /// rząd zasobów (3 akcje, mana), hotbar w sekcjach (Wspólne | Klasa | Przedmioty | Pasywne) oddzielonych
    /// czerwonymi kreskami i zakładki pod spodem. Klawisze 1-9 uruchamiają kolejne sloty.
    public class Hotbar : MonoBehaviour
    {
        [SerializeField] private LivePortrait portrait;
        [SerializeField] private Text nameText;
        [SerializeField] private Text hpText;
        [SerializeField] private Image hpFill;
        [SerializeField] private ItemSlotView meleeSlot;
        [SerializeField] private ItemSlotView rangedSlot;
        [SerializeField] private Text meleeText;
        [SerializeField] private Text rangedText;
        [SerializeField] private Image[] actionPips;
        [SerializeField] private Text manaText;
        [SerializeField] private RectTransform sectionsRoot;
        [SerializeField] private RectTransform sectionTemplate;
        [SerializeField] private Image dividerTemplate;
        [SerializeField] private HotbarSlot slotTemplate;
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private Text[] tabLabels;
        [SerializeField] private float slotSize = 58f;
        [SerializeField] private float slotSpacing = 4f;

        private const int Common = 0;
        private const int ClassSection = 1;
        private const int Items = 2;
        private const int Passive = 3;
        private const int SectionCount = 4;

        private static readonly Key[] DigitKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
        };

        private class Entry
        {
            public int Section;
            public string Icon;
            public string Count;
            public string Title;
            public string Body;
            public bool Enabled;
            public bool Selected;
            public Action Click;
        }

        private readonly List<RectTransform> _sections = new List<RectTransform>();
        private readonly List<Image> _dividers = new List<Image>();
        private readonly List<HotbarSlot> _slots = new List<HotbarSlot>();
        private readonly HotbarSlot[] _hotkeys = new HotbarSlot[9];

        /// Filtr zakładek: -1 = wszystko, 0-3 = jedna sekcja.
        private int _tab = -1;
        private string _signature = "";
        private Unit _shown;

        private void Awake()
        {
            sectionTemplate.gameObject.SetActive(false);
            dividerTemplate.gameObject.SetActive(false);
            slotTemplate.gameObject.SetActive(false);

            for (int i = 0; i < tabButtons.Length; i++)
            {
                int index = i;
                tabButtons[i].onClick.AddListener(() => SelectTab(index));
            }

            meleeSlot.Clicked = _ => RequestAttack();
            rangedSlot.Clicked = _ => RequestAttack();
        }

        private void SelectTab(int index)
        {
            // Ostatnia zakładka ("Własne") i ponowny klik pokazują wszystko
            int section = index < SectionCount ? index : -1;
            _tab = _tab == section ? -1 : section;
            _signature = "";
            Sfx.Play(SfxId.Click, 0.35f);
        }

        private static Unit CurrentUnit()
        {
            CombatManager cm = CombatManager.Instance;
            if (cm != null && cm.InCombat && cm.ActiveUnit != null && !cm.ActiveUnit.IsEnemy) return cm.ActiveUnit;
            return Selection.Current;
        }

        private void Update()
        {
            Unit unit = CurrentUnit();
            if (unit == null || unit.Stats == null) return;

            if (unit != _shown)
            {
                _shown = unit;
                portrait.Target = unit;
                _signature = "";
            }

            RefreshResources(unit);

            List<Entry> entries = BuildEntries(unit);
            string signature = Signature(unit, entries);
            if (signature != _signature)
            {
                _signature = signature;
                RefreshWeapons(unit);
                Layout(entries);
                RefreshTabs(unit);
            }

            HandleHotkeys();
        }

        // ------------------------------------------------------------------ zasoby i broń

        private void RefreshResources(Unit unit)
        {
            UnitStats s = unit.Stats;
            int hp = Mathf.Max(0, s.Hp);
            nameText.text = s.Name;
            hpText.text = $"{hp}/{s.MaxHp}";
            hpFill.rectTransform.anchorMax = new Vector2(s.MaxHp > 0 ? Mathf.Clamp01((float)hp / s.MaxHp) : 0f, 1f);

            CombatManager cm = CombatManager.Instance;
            bool combat = cm != null && cm.InCombat;
            bool active = combat && cm.ActiveUnit == unit;
            for (int i = 0; i < actionPips.Length; i++)
            {
                Color c;
                if (!combat) c = UiColors.Action;
                else if (active) c = i < unit.ActionsLeft ? UiColors.Action : UiColors.ActionSpent;
                else c = new Color(UiColors.Action.r * 0.45f, UiColors.Action.g * 0.45f, UiColors.Action.b * 0.45f, 1f);
                actionPips[i].color = c;
            }

            manaText.text = s.MaxMana > 0 ? $"Mana  {s.Mana}/{s.MaxMana}" : "";
        }

        private void RefreshWeapons(Unit unit)
        {
            UnitStats s = unit.Stats;
            ItemDef main = s.ItemIn(EquipSlot.MainHand);
            if (main != null) meleeSlot.SetItem(main, 1, s);
            else meleeSlot.SetCustom(UiArt.Icon("fists"), "", s.Weapon.Name, ItemInfo.WeaponLine(s.Weapon, s), UiColors.GoldDim);
            meleeText.text = $"+{ItemInfo.AttackBonus(s.Weapon, s)}   {ItemInfo.MinDamage(s.Weapon, s.AttributeFor(s.Weapon))}-{ItemInfo.MaxDamage(s.Weapon, s.AttributeFor(s.Weapon))}";

            ItemDef ranged = s.ItemIn(EquipSlot.Ranged);
            if (ranged != null && ranged.Weapon != null)
            {
                rangedSlot.SetItem(ranged, 1, s);
                Weapon w = ranged.Weapon;
                rangedText.text = $"+{ItemInfo.AttackBonus(w, s)}   {ItemInfo.MinDamage(w, s.AttributeFor(w))}-{ItemInfo.MaxDamage(w, s.AttributeFor(w))}";
            }
            else
            {
                rangedSlot.SetEmpty("crossbow", "Broń dystansowa");
                rangedText.text = "";
            }
        }

        private void RefreshTabs(Unit unit)
        {
            if (tabLabels.Length > ClassSection) tabLabels[ClassSection].text = string.IsNullOrEmpty(unit.Stats.ClassName) ? "Klasa" : unit.Stats.ClassName;
            for (int i = 0; i < tabLabels.Length; i++)
            {
                bool on = _tab == -1 ? i == tabLabels.Length - 1 : i == _tab;
                tabLabels[i].color = on ? UiColors.Gold : UiColors.TextDim;
            }
        }

        // ------------------------------------------------------------------ wpisy

        private List<Entry> BuildEntries(Unit unit)
        {
            var list = new List<Entry>();
            UnitStats s = unit.Stats;
            CombatManager cm = CombatManager.Instance;
            bool combat = cm != null && cm.InCombat;
            bool myTurn = combat && cm.IsPlayerTurn && cm.ActiveUnit == unit;
            bool canAct = myTurn && unit.ActionsLeft > 0;
            bool alive = s.IsAlive;

            // Wspólne
            ItemDef main = s.ItemIn(EquipSlot.MainHand);
            list.Add(new Entry
            {
                Section = Common,
                Icon = main != null ? main.Icon : "fists",
                Title = $"Atak: {s.Weapon.Name}",
                Body = ItemInfo.WeaponLine(s.Weapon, s) + "\n\n<color=#a09a8c>" +
                       (combat ? "Koszt: 1 akcja. Wybierz wroga w zasięgu broni." : "Kliknij wroga na mapie, aby rozpocząć walkę.") + "</color>",
                Enabled = canAct,
                Selected = myTurn && cm.IsAttackMode,
                Click = RequestAttack
            });

            ItemDef ranged = s.ItemIn(EquipSlot.Ranged);
            if (ranged != null && ranged.Weapon != null)
            {
                list.Add(new Entry
                {
                    Section = Common,
                    Icon = ranged.Icon,
                    Title = $"Strzał: {ranged.Name}",
                    Body = ItemInfo.WeaponLine(ranged.Weapon, s) + "\n\n<color=#a09a8c>Koszt: 1 akcja. Cel dalej niż 1 pole.</color>",
                    Enabled = canAct,
                    Selected = myTurn && cm.IsAttackMode,
                    Click = RequestAttack
                });
            }

            list.Add(new Entry
            {
                Section = Common,
                Icon = "move",
                Title = "Ruch",
                Body = $"Przejdź do {s.MoveRange} pól.\n\n<color=#a09a8c>Koszt: 1 akcja.</color>",
                Enabled = canAct,
                Selected = myTurn && cm.IsMoveMode,
                Click = () => { if (CombatManager.Instance != null) CombatManager.Instance.RequestMove(); }
            });

            // Klasa
            foreach (Ability ability in s.Abilities)
            {
                Ability a = ability;
                if (a.IsPassive) continue;
                bool outOfCombatHeal = !combat && alive && a.Effect == AbilityEffect.Heal && s.Mana >= a.ManaCost;
                list.Add(new Entry
                {
                    Section = ClassSection,
                    Icon = a.Icon,
                    Count = a.ManaCost > 0 ? a.ManaCost.ToString() : "",
                    Title = a.Name,
                    Body = ItemInfo.AbilityBody(a) + (combat || a.Effect == AbilityEffect.Heal ? "" : "\n\n<color=#e08080>Tylko w walce.</color>"),
                    Enabled = combat ? canAct && cm.CanUse(a) : outOfCombatHeal,
                    Selected = myTurn && cm.PendingAbility == a,
                    Click = () =>
                    {
                        CombatManager m = CombatManager.Instance;
                        if (m != null && m.InCombat) m.RequestAbility(a);
                        else HealOutOfCombat(unit, a);
                    }
                });
            }

            // Przedmioty (mikstury z plecaka tej postaci)
            foreach (ItemStack stack in s.Backpack.Where(st => st.Def.Kind == ItemKind.Potion).GroupBy(st => st.Def).Select(g => new ItemStack(g.Key, g.Sum(st => st.Count))))
            {
                ItemDef def = stack.Def;
                list.Add(new Entry
                {
                    Section = Items,
                    Icon = def.Icon,
                    Count = stack.Count > 1 ? stack.Count.ToString() : "",
                    Title = ItemInfo.Title(def),
                    Body = ItemInfo.Body(def, s) + "\n\n<color=#a09a8c>" + (combat ? "Koszt: 1 akcja." : "Kliknij, aby użyć.") + "</color>",
                    Enabled = combat ? canAct : alive,
                    Click = () =>
                    {
                        CombatManager m = CombatManager.Instance;
                        if (m != null && m.InCombat) m.RequestItem(def.Id);
                        else UseItem(unit, def);
                    }
                });
            }

            // Pasywne
            foreach (Ability passive in s.Abilities.Where(a => a.IsPassive))
            {
                list.Add(new Entry { Section = Passive, Icon = passive.Icon, Title = passive.Name, Body = ItemInfo.AbilityBody(passive), Enabled = true });
            }
            list.Add(new Entry { Section = Passive, Icon = "passive", Title = "Opanowanie broni", Body = $"{s.Weapon.Name}: +{s.MasteryFor(s.Weapon)} do rzutu ataku." + (s.RangedWeapon != null ? $"\n{s.RangedWeapon.Name}: +{s.MasteryFor(s.RangedWeapon)}." : ""), Enabled = true });
            list.Add(new Entry { Section = Passive, Icon = "cloak", Title = "Unik", Body = $"{s.DodgePct}% szans, że atak wroga chybi.", Enabled = true });
            list.Add(new Entry { Section = Passive, Icon = "strike", Title = "Trafienie krytyczne", Body = $"{s.CritPct}% szans na podwojenie kości obrażeń.", Enabled = true });
            return list;
        }

        private string Signature(Unit unit, List<Entry> entries)
        {
            var sb = new StringBuilder();
            sb.Append(unit.GetInstanceID()).Append('|').Append(_tab).Append('|');
            UnitStats s = unit.Stats;
            ItemDef main = s.ItemIn(EquipSlot.MainHand);
            ItemDef ranged = s.ItemIn(EquipSlot.Ranged);
            sb.Append(main != null ? main.Id : "-").Append(ranged != null ? ranged.Id : "-").Append(s.MasteryFor(s.Weapon)).Append(s.Strength).Append(s.Dexterity).Append('|');
            foreach (Entry e in entries)
            {
                sb.Append(e.Section).Append(e.Title).Append(e.Count).Append(e.Enabled ? '1' : '0').Append(e.Selected ? '1' : '0').Append(e.Body.Length).Append(';');
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ układ

        private void Layout(List<Entry> entries)
        {
            for (int i = 0; i < _hotkeys.Length; i++) _hotkeys[i] = null;

            int slotIndex = 0;
            int sectionIndex = 0;
            int dividerIndex = 0;
            int sibling = 0;
            int hotkey = 1;

            for (int section = 0; section < SectionCount; section++)
            {
                if (_tab != -1 && _tab != section) continue;
                List<Entry> part = entries.Where(e => e.Section == section).ToList();
                if (part.Count == 0) continue;

                if (sectionIndex > 0)
                {
                    Image divider = Divider(dividerIndex++);
                    divider.transform.SetSiblingIndex(sibling++);
                }

                RectTransform container = Section(sectionIndex++);
                container.SetSiblingIndex(sibling++);
                int columns = Mathf.CeilToInt(part.Count / 2f);
                float width = columns * slotSize + (columns - 1) * slotSpacing;
                var element = container.GetComponent<LayoutElement>();
                element.preferredWidth = width;
                element.minWidth = width;

                foreach (Entry e in part)
                {
                    HotbarSlot slot = Slot(slotIndex++);
                    if (slot.transform.parent != container) slot.transform.SetParent(container, false);
                    slot.transform.SetAsLastSibling();

                    string key = "";
                    if (e.Click != null && hotkey <= 9)
                    {
                        key = hotkey.ToString();
                        _hotkeys[hotkey - 1] = slot;
                        hotkey++;
                    }

                    slot.Set(UiArt.Icon(e.Icon), key, e.Count, e.Title, e.Body, e.Enabled, e.Selected);
                    slot.Clicked = e.Click;
                }
            }

            for (int i = slotIndex; i < _slots.Count; i++) _slots[i].gameObject.SetActive(false);
            for (int i = sectionIndex; i < _sections.Count; i++) _sections[i].gameObject.SetActive(false);
            for (int i = dividerIndex; i < _dividers.Count; i++) _dividers[i].gameObject.SetActive(false);
        }

        private RectTransform Section(int index)
        {
            while (_sections.Count <= index)
            {
                RectTransform rt = Instantiate(sectionTemplate, sectionsRoot);
                rt.name = "Sekcja" + _sections.Count;
                _sections.Add(rt);
            }
            RectTransform section = _sections[index];
            if (!section.gameObject.activeSelf) section.gameObject.SetActive(true);
            return section;
        }

        private Image Divider(int index)
        {
            while (_dividers.Count <= index)
            {
                Image img = Instantiate(dividerTemplate, sectionsRoot);
                img.name = "Kreska" + _dividers.Count;
                _dividers.Add(img);
            }
            Image divider = _dividers[index];
            if (!divider.gameObject.activeSelf) divider.gameObject.SetActive(true);
            return divider;
        }

        private HotbarSlot Slot(int index)
        {
            while (_slots.Count <= index)
            {
                HotbarSlot slot = Instantiate(slotTemplate, sectionsRoot);
                slot.name = "Slot" + _slots.Count;
                _slots.Add(slot);
            }
            HotbarSlot s = _slots[index];
            if (!s.gameObject.activeSelf) s.gameObject.SetActive(true);
            return s;
        }

        // ------------------------------------------------------------------ akcje

        private void HandleHotkeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (DialogueManager.IsOpen || DiceRollOverlay.IsOpen || PauseMenu.IsPaused || InventoryWindow.IsOpen) return;

            for (int i = 0; i < DigitKeys.Length; i++)
            {
                if (kb[DigitKeys[i]].wasPressedThisFrame && _hotkeys[i] != null && _hotkeys[i].gameObject.activeInHierarchy)
                {
                    _hotkeys[i].Press();
                }
            }
        }

        private static void RequestAttack()
        {
            CombatManager cm = CombatManager.Instance;
            if (cm != null && cm.InCombat) cm.RequestAttack();
        }

        private static void HealOutOfCombat(Unit caster, Ability ability)
        {
            if (caster == null || caster.Stats == null || ability.Effect != AbilityEffect.Heal) return;
            if (caster.Stats.Mana < ability.ManaCost)
            {
                Sfx.Play(SfxId.Error, 0.4f);
                return;
            }

            Unit target = Party.Members()
                .Where(m => m.Stats.IsAlive && m.Stats.Hp < m.Stats.MaxHp)
                .OrderBy(m => (float)m.Stats.Hp / m.Stats.MaxHp)
                .FirstOrDefault();
            if (target == null)
            {
                Fx.Banner("Nikt nie potrzebuje leczenia", UiColors.TextDim, 1.2f);
                Sfx.Play(SfxId.Error, 0.4f);
                return;
            }

            caster.Stats.Mana -= ability.ManaCost;
            int heal = Dice.RollDice(ability.DiceCount, ability.DiceSides) + ability.Bonus;
            int before = target.Stats.Hp;
            target.Stats.Hp = Mathf.Min(target.Stats.MaxHp, target.Stats.Hp + heal);
            int healed = target.Stats.Hp - before;

            caster.PlayTrigger("Item");
            Fx.Popup(target.transform.position + Vector3.up, $"+{healed}", UiColors.Success, 1.2f);
            if (target.Visuals != null) target.Visuals.Flash(UiColors.Success, 0.8f);
            Sfx.Play(SfxId.Heal);
            GameLog.Add($"{caster.Stats.Name}: {ability.Name} na {target.Stats.Name}, <color=#8fe08f>+{healed} HP</color>");
            Party.NotifyChanged();
        }

        private static void UseItem(Unit user, ItemDef def)
        {
            if (user == null || user.Stats == null || !user.Stats.IsAlive) return;
            ItemStack stack = user.Stats.Backpack.FirstOrDefault(st => st.Def == def);
            string result = Inventory.Use(user.Stats, stack);
            if (result == null)
            {
                Sfx.Play(SfxId.Error, 0.4f);
                return;
            }

            Fx.Popup(user.transform.position + Vector3.up, result, UiColors.Success, 1.1f);
            if (user.Visuals != null) user.Visuals.Flash(UiColors.Success, 0.8f);
            Sfx.Play(SfxId.Heal);
            GameLog.Add($"{user.Stats.Name} używa: {def.Name} ({result})");
            Party.NotifyChanged();
        }
    }
}
