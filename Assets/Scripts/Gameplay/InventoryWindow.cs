using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using RPG.Combat;
using RPG.Dialogue;
using RPG.Prototype;
using RPG.Rules;
using RPG.UI;

namespace RPG.Gameplay
{
    /// Okno postaci i ekwipunku jak w BG3: nagłówek (imię, poziom, PD, złoto), lewa kolumna (cechy w rzędach
    /// z umiejętnościami pod spodem i plusami po awansie), środek (postać ze slotami stroju, broń, tarcza KP,
    /// pionowe skale broni 1-20 z przedziałami, statystyki, stany i zdolności), prawa strona (plecak w siatce).
    /// Przedmioty przeciąga się (przytrzymaj i przesuń): na slot postaci, w inne miejsce plecaka, na portret
    /// innej postaci. LPM: załóż / użyj, PPM: daj następnej postaci, klik na slot postaci: zdejmij. Klawisz I.
    public class InventoryWindow : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Text nameText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Image xpFill;
        [SerializeField] private Text xpText;
        [SerializeField] private Text goldText;
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private Text[] tabLabels;

        [SerializeField] private Text raceClassText;
        [SerializeField] private TraitPanel traitPanel;
        [SerializeField] private Text statsText;
        [SerializeField] private Text detailsText;

        [SerializeField] private LivePortrait paperdoll;
        [SerializeField] private ItemSlotView[] equipSlots;
        [SerializeField] private WeaponScale meleeScale;
        [SerializeField] private WeaponScale rangedScale;
        [SerializeField] private Text armorClassText;

        [SerializeField] private RectTransform grid;
        [SerializeField] private ItemSlotView slotTemplate;
        [SerializeField] private InputField searchField;
        [SerializeField] private Button sortButton;
        [SerializeField] private Text sortLabel;
        [SerializeField] private Image weightFill;
        [SerializeField] private Text weightText;
        [SerializeField] private Text hintText;

        private const int MinGridSlots = 48;

        private static readonly string[] SlotIcons = { "sword", "shield", "crossbow", "helmet", "cloak", "armor", "gloves", "boots", "amulet", "ring", "ring" };
        private static readonly string[] SlotNames = { "Broń główna", "Druga ręka", "Broń dystansowa", "Hełm", "Płaszcz", "Pancerz", "Rękawice", "Buty", "Amulet", "Pierścień", "Pierścień" };
        private static readonly string[] SortNames = { "Rodzaj", "Nazwa", "Wartość", "Waga" };

        public static InventoryWindow Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.panel.activeSelf;

        private readonly List<ItemSlotView> _gridSlots = new List<ItemSlotView>();
        /// Stos pokazany w danym slocie siatki (null = pusty slot).
        private readonly List<ItemStack> _gridStacks = new List<ItemStack>();
        private int _tab;
        private int _sort;
        private Unit _unit;

        private void Awake()
        {
            Instance = this;
            panel.SetActive(false);
            slotTemplate.gameObject.SetActive(false);

            openButton.onClick.AddListener(Toggle);
            closeButton.onClick.AddListener(Close);
            prevButton.onClick.AddListener(() => Cycle(-1));
            nextButton.onClick.AddListener(() => Cycle(1));
            sortButton.onClick.AddListener(SortBackpack);
            searchField.onValueChanged.AddListener(_ => Refresh());

            for (int i = 0; i < tabButtons.Length; i++)
            {
                int index = i;
                tabButtons[i].onClick.AddListener(() =>
                {
                    _tab = index;
                    Sfx.Play(SfxId.Click, 0.35f);
                    Refresh();
                });
            }

            for (int i = 0; i < equipSlots.Length; i++)
            {
                var slot = (EquipSlot)i;
                ItemSlotView view = equipSlots[i];
                view.Clicked = button => OnEquippedClicked(slot, button);
                view.Draggable = true;
                view.DroppedOnSlot = target => OnEquippedDropped(slot, target);
                view.DroppedOnUnit = unit => OnEquippedDroppedOnUnit(slot, unit);
            }

            Party.Changed += OnChanged;
            Selection.Changed += OnChanged;
        }

        private void OnDestroy()
        {
            Party.Changed -= OnChanged;
            Selection.Changed -= OnChanged;
        }

        private void OnChanged()
        {
            if (panel.activeSelf) Refresh();
        }

        private void Update()
        {
            if (panel.activeSelf && UiInput.TakeEscape())
            {
                Close();
                return;
            }

            bool typing = searchField.isFocused;
            bool blocked = DialogueManager.IsOpen || PauseMenu.IsPaused || DiceRollOverlay.IsOpen || typing;
            if (!blocked && Keyboard.current != null && Keyboard.current.iKey.wasPressedThisFrame) Toggle();

            // Wybrana postać mogła się zmienić bez zdarzenia (np. lider znaleziony dopiero teraz)
            if (panel.activeSelf && Selection.Current != _unit) Refresh();
        }

        public void Toggle()
        {
            if (panel.activeSelf) Close();
            else Open();
        }

        public void Open()
        {
            if (DialogueManager.IsOpen) return;
            panel.SetActive(true);
            Sfx.Play(SfxId.Click);
            Refresh();
        }

        public void Close()
        {
            if (!panel.activeSelf) return;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == searchField.gameObject)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
            panel.SetActive(false);
        }

        private void Cycle(int direction)
        {
            List<Unit> members = Party.Members();
            if (members.Count == 0) return;
            int index = Mathf.Max(0, members.IndexOf(Selection.Current));
            index = (index + direction + members.Count) % members.Count;
            Selection.Select(members[index]);
            Sfx.Play(SfxId.Click, 0.35f);
        }

        // ------------------------------------------------------------------ odświeżanie

        private void Refresh()
        {
            _unit = Selection.Current;
            if (_unit == null || _unit.Stats == null) return;
            UnitStats s = _unit.Stats;

            RefreshHeader(s);
            RefreshLeft(s);
            RefreshPaperdoll(s);
            RefreshBackpack(s);
        }

        private void RefreshHeader(UnitStats s)
        {
            nameText.text = s.Name;
            subtitleText.text = $"Poziom {s.Level}   {s.Race}   {s.ClassName}";
            xpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)s.Xp / s.XpToNext), 1f);
            xpText.text = $"PD {s.Xp}/{s.XpToNext}";
            goldText.text = Party.Gold.ToString();

            for (int i = 0; i < tabLabels.Length; i++) tabLabels[i].color = i == _tab ? UiColors.Gold : UiColors.TextDim;
        }

        private void RefreshLeft(UnitStats s)
        {
            raceClassText.text = $"<b>{s.Race}</b>   <color=#{UiColors.Hex(UiColors.Gold)}>{s.ClassName}</color>   <color=#a09a8c>poziom {s.Level}</color>";
            traitPanel.Show(s);

            var sb = new StringBuilder();
            sb.Append($"HP  <b>{Mathf.Max(0, s.Hp)}/{s.MaxHp}</b>\n");
            if (s.UsesOrbs) sb.Append($"Kule  <b><color=#f26a55>{s.Orbs[0]}</color> / <color=#62d96a>{s.Orbs[1]}</color> / <color=#6a90ff>{s.Orbs[2]}</color></b>\n");
            else sb.Append(s.MaxMana > 0 ? $"Mana  <b>{s.Mana}/{s.MaxMana}</b>\n" : "Mana  <color=#a09a8c>-</color>\n");
            sb.Append($"Inicjatywa  <b>+{s.Initiative}</b>\n");
            sb.Append($"Unik  <b>{s.DodgePct}%</b>\n");
            sb.Append($"Trafienie krytyczne  <b>{s.CritPct}%</b>\n");
            sb.Append($"Ruch  <b>{s.MoveRange} pól</b>\n");
            sb.Append($"Opanowanie: {s.Weapon.Name}  <b>+{s.MasteryFor(s.Weapon)}</b>\n");
            if (s.RangedWeapon != null) sb.Append($"Opanowanie: {s.RangedWeapon.Name}  <b>+{s.MasteryFor(s.RangedWeapon)}</b>\n");
            sb.Append($"Udźwig  <b>{s.CarryCapacity:0} kg</b>");
            statsText.text = sb.ToString();

            detailsText.text = _tab == 1 ? AbilitiesText(s) : ConditionsText(s);
        }

        private static string ConditionsText(UnitStats s)
        {
            List<string> conditions = s.Conditions();
            var sb = new StringBuilder();
            sb.Append(conditions.Count > 0 ? string.Join("\n", conditions) : "<color=#a09a8c>Brak stanów</color>");
            sb.Append("\n\n<color=#a09a8c>Odporności: brak</color>");
            return sb.ToString();
        }

        private static string AbilitiesText(UnitStats s)
        {
            var sb = new StringBuilder();
            if (s.Abilities.Count == 0) sb.Append("<color=#a09a8c>Brak zdolności</color>\n");
            foreach (Ability a in s.Abilities)
            {
                if (a.IsPassive)
                {
                    sb.Append($"<b>{a.Name}</b>  <color=#a09a8c>(bierna)</color>\n");
                    continue;
                }
                string cost = a.ManaCost > 0 ? $", {a.ManaCost} many" : "";
                sb.Append($"<b>{a.Name}</b>  <color=#a09a8c>({a.ActionCost} akcja{cost})</color>\n");
            }
            return sb.ToString();
        }

        private void RefreshPaperdoll(UnitStats s)
        {
            paperdoll.Target = _unit;

            for (int i = 0; i < equipSlots.Length; i++)
            {
                ItemDef item = s.ItemIn((EquipSlot)i);
                if (item != null) equipSlots[i].SetItem(item, 1, s);
                else equipSlots[i].SetEmpty(i < SlotIcons.Length ? SlotIcons[i] : null, i < SlotNames.Length ? SlotNames[i] : "");
            }

            Weapon melee = s.Weapon;
            meleeScale.Set(melee, ItemInfo.AttackBonus(melee, s), s.AttributeFor(melee) / 3, melee.Name);
            Weapon ranged = s.RangedWeapon;
            if (ranged != null) rangedScale.Set(ranged, ItemInfo.AttackBonus(ranged, s), s.AttributeFor(ranged) / 3, ranged.Name);
            else rangedScale.Set(null, 0, 0, "<color=#a09a8c>Brak broni\ndystansowej</color>");
            armorClassText.text = s.Armor.ToString();
        }

        private void RefreshBackpack(UnitStats s)
        {
            List<ItemStack> cells = LayOut(s.Backpack);
            int slotCount = cells.Count;

            while (_gridSlots.Count < slotCount)
            {
                ItemSlotView view = Instantiate(slotTemplate, grid);
                view.name = "Slot" + _gridSlots.Count;
                view.gameObject.SetActive(true);
                view.Draggable = true;
                _gridSlots.Add(view);
            }

            _gridStacks.Clear();
            for (int i = 0; i < _gridSlots.Count; i++)
            {
                ItemSlotView view = _gridSlots[i];
                bool visible = i < slotCount;
                if (view.gameObject.activeSelf != visible) view.gameObject.SetActive(visible);

                ItemStack stack = visible ? cells[i] : null;
                _gridStacks.Add(stack);
                if (!visible) continue;

                if (stack != null)
                {
                    view.SetItem(stack.Def, stack.Count, s);
                    view.Clicked = button => OnBackpackClicked(stack, button);
                    view.DroppedOnSlot = target => OnBackpackDropped(stack, target);
                    view.DroppedOnUnit = unit => GiveTo(stack, unit);
                }
                else
                {
                    view.SetEmpty(null, "");
                    view.Clicked = null;
                    view.DroppedOnSlot = null;
                    view.DroppedOnUnit = null;
                }
            }

            float weight = Inventory.Weight(s);
            float capacity = s.CarryCapacity;
            weightFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(weight / capacity), 1f);
            weightFill.color = weight > capacity ? UiColors.Failure : UiColors.GoldDim;
            weightText.text = $"{weight:0.#} / {capacity:0} kg";
            sortLabel.text = $"Sortuj: {SortNames[_sort]}";

            Unit next = NextMember();
            string giveTo = next != null ? next.Stats.Name : "-";
            hintText.text = $"Przeciągnij: załóż / przenieś / daj (na portret)     LPM: załóż / użyj     PPM: daj ({giveTo})     Klik na slot postaci: zdejmij";
        }

        /// Zawartość pól siatki. Bez wyszukiwania każdy przedmiot stoi na swoim polu (GridIndex), nowe trafiają
        /// na pierwsze wolne. Przy wyszukiwaniu pasujące przedmioty są pokazane po kolei.
        private List<ItemStack> LayOut(List<ItemStack> backpack)
        {
            var cells = new List<ItemStack>();
            if (Query.Length > 0)
            {
                cells.AddRange(Filtered(backpack));
                int filteredCount = Mathf.Max(MinGridSlots, Mathf.CeilToInt((cells.Count + 1) / 8f) * 8);
                while (cells.Count < filteredCount) cells.Add(null);
                return cells;
            }

            var used = new HashSet<int>();
            foreach (ItemStack st in backpack)
            {
                if (st.GridIndex >= 0 && !used.Add(st.GridIndex)) st.GridIndex = -1;
            }
            int free = 0;
            foreach (ItemStack st in backpack)
            {
                if (st.GridIndex >= 0) continue;
                while (used.Contains(free)) free++;
                st.GridIndex = free;
                used.Add(free);
            }

            int last = used.Count > 0 ? used.Max() : -1;
            int count = Mathf.Max(MinGridSlots, Mathf.CeilToInt((Mathf.Max(last + 1, backpack.Count) + 1) / 8f) * 8);
            for (int i = 0; i < count; i++) cells.Add(null);
            foreach (ItemStack st in backpack) cells[st.GridIndex] = st;
            return cells;
        }

        private IEnumerable<ItemStack> Filtered(IEnumerable<ItemStack> stacks)
        {
            string query = Query;
            if (query.Length == 0) return stacks;
            return stacks.Where(st => st.Def.Name.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private string Query => searchField.text != null ? searchField.text.Trim() : "";

        /// Sortuje plecak na stałe wg bieżącego trybu i przechodzi do następnego (kolejność potem można zmieniać przeciąganiem).
        private void SortBackpack()
        {
            if (_unit == null || _unit.Stats == null) return;
            List<ItemStack> backpack = _unit.Stats.Backpack;
            List<ItemStack> sorted;
            switch (_sort)
            {
                case 1: sorted = backpack.OrderBy(st => st.Def.Name).ToList(); break;
                case 2: sorted = backpack.OrderByDescending(st => st.Def.Value).ThenBy(st => st.Def.Name).ToList(); break;
                case 3: sorted = backpack.OrderByDescending(st => st.Def.Weight).ThenBy(st => st.Def.Name).ToList(); break;
                default: sorted = backpack.OrderBy(st => (int)st.Def.Kind).ThenBy(st => st.Def.Name).ToList(); break;
            }
            backpack.Clear();
            backpack.AddRange(sorted);
            for (int i = 0; i < backpack.Count; i++) backpack[i].GridIndex = i;

            _sort = (_sort + 1) % SortNames.Length;
            Sfx.Play(SfxId.Click, 0.35f);
            Refresh();
        }

        // ------------------------------------------------------------------ akcje

        private static bool InCombat => CombatManager.Instance != null && CombatManager.Instance.InCombat;

        private bool CanChangeEquipment()
        {
            if (!InCombat) return true;
            Fx.Banner("Nie można zmieniać ekwipunku w walce", UiColors.TextDim, 1.2f);
            Sfx.Play(SfxId.Error, 0.4f);
            return false;
        }

        private void OnBackpackClicked(ItemStack stack, PointerEventData.InputButton button)
        {
            if (_unit == null || _unit.Stats == null || !_unit.Stats.Backpack.Contains(stack)) return;
            UnitStats s = _unit.Stats;

            if (button == PointerEventData.InputButton.Right)
            {
                GiveTo(stack, NextMember());
                return;
            }
            if (button != PointerEventData.InputButton.Left) return;

            if (InCombat)
            {
                Fx.Banner("W walce używaj hotbara", UiColors.TextDim, 1.2f);
                Sfx.Play(SfxId.Error, 0.4f);
                return;
            }

            if (stack.Def.IsEquipment)
            {
                Inventory.Equip(s, stack);
                Sfx.Play(SfxId.Pickup, 0.5f);
                GameLog.Add($"{s.Name} zakłada: {stack.Def.Name}");
                Party.NotifyChanged();
                return;
            }

            if (stack.Def.Kind == ItemKind.Potion)
            {
                if (!s.IsAlive)
                {
                    Sfx.Play(SfxId.Error, 0.4f);
                    return;
                }
                string result = Inventory.Use(s, stack);
                if (result == null) return;
                Fx.Popup(_unit.transform.position + Vector3.up, result, UiColors.Success, 1.1f);
                Sfx.Play(SfxId.Heal);
                GameLog.Add($"{s.Name} używa: {stack.Def.Name} ({result})");
                Party.NotifyChanged();
                return;
            }

            Sfx.Play(SfxId.Error, 0.3f);
        }

        private void OnEquippedClicked(EquipSlot slot, PointerEventData.InputButton button)
        {
            if (button != PointerEventData.InputButton.Left || _unit == null || _unit.Stats == null) return;
            ItemDef item = _unit.Stats.ItemIn(slot);
            if (item == null || !CanChangeEquipment()) return;

            Inventory.Unequip(_unit.Stats, slot);
            Sfx.Play(SfxId.Click, 0.5f);
            GameLog.Add($"{_unit.Stats.Name} zdejmuje: {item.Name}");
            Party.NotifyChanged();
        }

        /// Przedmiot z plecaka upuszczony na slot postaci (załóż) albo na inne miejsce plecaka (przenieś).
        private void OnBackpackDropped(ItemStack stack, ItemSlotView target)
        {
            if (_unit == null || _unit.Stats == null || !_unit.Stats.Backpack.Contains(stack)) return;
            UnitStats s = _unit.Stats;

            int equipIndex = System.Array.IndexOf(equipSlots, target);
            if (equipIndex >= 0)
            {
                var slot = (EquipSlot)equipIndex;
                if (!Inventory.Fits(stack.Def, slot))
                {
                    GameLog.Add($"{stack.Def.Name} nie pasuje do slotu: {SlotNames[equipIndex]}.");
                    Sfx.Play(SfxId.Error, 0.4f);
                    return;
                }
                if (!CanChangeEquipment()) return;

                Inventory.EquipTo(s, stack, slot);
                Sfx.Play(SfxId.Pickup, 0.5f);
                GameLog.Add($"{s.Name} zakłada: {stack.Def.Name}");
                Party.NotifyChanged();
                return;
            }

            int gridIndex = _gridSlots.IndexOf(target);
            if (gridIndex < 0) return;
            if (Query.Length > 0)
            {
                GameLog.Add("Wyczyść wyszukiwanie, żeby układać plecak.");
                Sfx.Play(SfxId.Error, 0.3f);
                return;
            }

            // Przeniesienie w plecaku: na puste pole albo zamiana z przedmiotem, który tam leży
            ItemStack other = gridIndex < _gridStacks.Count ? _gridStacks[gridIndex] : null;
            if (other == stack) return;
            if (other != null) other.GridIndex = stack.GridIndex;
            stack.GridIndex = gridIndex;
            Sfx.Play(SfxId.Click, 0.35f);
            Party.NotifyChanged();
        }

        /// Przedmiot ze slotu postaci upuszczony na plecak (zdejmij w to miejsce) albo na drugi slot pierścienia.
        private void OnEquippedDropped(EquipSlot slot, ItemSlotView target)
        {
            if (_unit == null || _unit.Stats == null) return;
            UnitStats s = _unit.Stats;
            ItemDef item = s.ItemIn(slot);
            if (item == null) return;

            int equipIndex = System.Array.IndexOf(equipSlots, target);
            if (equipIndex >= 0)
            {
                var other = (EquipSlot)equipIndex;
                if (other == slot || !Inventory.Fits(item, other))
                {
                    if (other != slot) Sfx.Play(SfxId.Error, 0.4f);
                    return;
                }
                if (!CanChangeEquipment()) return;

                // Zamiana pierścieni miejscami
                ItemDef swapped = s.ItemIn(other);
                s.Equipped[other] = item;
                if (swapped != null) s.Equipped[slot] = swapped;
                else s.Equipped.Remove(slot);
                Sfx.Play(SfxId.Click, 0.4f);
                Party.NotifyChanged();
                return;
            }

            int gridIndex = _gridSlots.IndexOf(target);
            if (gridIndex < 0 || !CanChangeEquipment()) return;

            // Na wskazane pole, gdy jest wolne; inaczej na pierwsze wolne
            ItemStack at = gridIndex < _gridStacks.Count ? _gridStacks[gridIndex] : null;
            Inventory.UnequipTo(s, slot, at == null && Query.Length == 0 ? gridIndex : -1);
            Sfx.Play(SfxId.Click, 0.5f);
            GameLog.Add($"{s.Name} zdejmuje: {item.Name}");
            Party.NotifyChanged();
        }

        /// Przedmiot ze slotu postaci upuszczony na portret innej postaci: zdejmij i oddaj.
        private void OnEquippedDroppedOnUnit(EquipSlot slot, Unit unit)
        {
            if (_unit == null || _unit.Stats == null || unit == null || unit == _unit || unit.Stats == null) return;
            ItemDef item = _unit.Stats.ItemIn(slot);
            if (item == null || !CanChangeEquipment()) return;

            _unit.Stats.Equipped.Remove(slot);
            Inventory.Add(unit.Stats, item);
            Sfx.Play(SfxId.Pickup, 0.5f);
            GameLog.Add($"{_unit.Stats.Name} daje {unit.Stats.Name}: {item.Name}");
            Party.NotifyChanged();
        }

        private Unit NextMember()
        {
            List<Unit> members = Party.Members();
            if (members.Count < 2 || _unit == null) return null;
            int index = members.IndexOf(_unit);
            return members[(index + 1 + members.Count) % members.Count];
        }

        private void GiveTo(ItemStack stack, Unit receiver)
        {
            if (_unit == null || _unit.Stats == null || receiver == null || receiver == _unit || receiver.Stats == null) return;
            if (!_unit.Stats.Backpack.Contains(stack)) return;

            _unit.Stats.Backpack.Remove(stack);
            Inventory.Add(receiver.Stats, stack.Def, stack.Count);
            Sfx.Play(SfxId.Pickup, 0.5f);
            GameLog.Add($"{_unit.Stats.Name} daje {receiver.Stats.Name}: {stack.Def.Name}" + (stack.Count > 1 ? $" x{stack.Count}" : ""));
            Party.NotifyChanged();
        }
    }
}
