using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using RPG.Prototype;
using RPG.Rules;
using RPG.UI;

namespace RPG.Gameplay
{
    /// Okno skrzyni (jak w BG3): siatka ikon z rzadkością, LPM bierze przedmiot, "Weź wszystko".
    /// Zamknięta skrzynia: klucz albo wytrych (okno rzutu k20 + Zwinne dłonie najzręczniejszej postaci).
    public class LootWindow : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text statusText;
        [SerializeField] private RectTransform grid;
        [SerializeField] private ItemSlotView slotTemplate;
        [SerializeField] private Button lockButton;
        [SerializeField] private Text lockLabel;
        [SerializeField] private Button takeAllButton;
        [SerializeField] private Button closeButton;

        private const string LockSkill = "Zwinne dłonie";
        private const int MinSlots = 12;

        public static LootWindow Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance._chest != null;

        private readonly List<ItemSlotView> _slots = new List<ItemSlotView>();
        private Chest _chest;
        private bool _busy;

        private void Awake()
        {
            Instance = this;
            slotTemplate.gameObject.SetActive(false);
            panel.SetActive(false);
            lockButton.onClick.AddListener(OnLock);
            takeAllButton.onClick.AddListener(TakeAll);
            closeButton.onClick.AddListener(Close);
        }

        private void Update()
        {
            if (_chest == null || DiceRollOverlay.IsOpen) return;

            if (UiInput.TakeEscape())
            {
                Close();
                return;
            }

            PartyMember leader = Party.Leader;
            if (leader != null)
            {
                Vector2Int a = leader.CurrentCell;
                Vector2Int b = _chest.Cell;
                if (Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y)) > 2) Close();
            }
        }

        public void Open(Chest chest)
        {
            _chest = chest;
            _busy = false;
            panel.SetActive(true);
            statusText.text = "";
            if (!chest.Locked)
            {
                chest.ShowOpen();
                Sfx.Play(SfxId.Chest);
            }
            Refresh();
        }

        public void Close()
        {
            _busy = false;
            _chest = null;
            panel.SetActive(false);
        }

        private void Refresh()
        {
            if (_chest == null) return;
            titleText.text = _chest.DisplayName;

            if (_chest.Locked)
            {
                ItemDef key = ItemDb.Get(_chest.KeyItemId);
                bool hasKey = key != null && Party.CountItem(key.Id) > 0;
                Unit picker = BestLockpicker();
                string who = picker != null ? picker.Stats.Name : "Drużyna";
                int bonus = picker != null ? picker.Stats.SkillValue(LockSkill) : 0;

                if (!_busy) statusText.text = $"Zamknięta na klucz.\n<color=#a09a8c>Trudność zamka {_chest.LockDifficulty}. {who}: {LockSkill} +{bonus}</color>";
                lockButton.gameObject.SetActive(true);
                lockButton.interactable = !_busy;
                lockLabel.text = hasKey ? $"Użyj klucza: {key.Name}" : $"[{LockSkill.ToUpperInvariant()}] Otwórz wytrychem";
                takeAllButton.gameObject.SetActive(false);
                ShowContents(new List<ItemStack>(), 0, false);
                return;
            }

            lockButton.gameObject.SetActive(false);
            Loot contents = _chest.Contents;
            takeAllButton.gameObject.SetActive(!contents.IsEmpty);
            if (contents.IsEmpty && !_busy) statusText.text = "<color=#a09a8c>Skrzynia jest pusta.</color>";
            else if (!_busy) statusText.text = "<color=#a09a8c>LPM: weź przedmiot</color>";
            ShowContents(contents.Items, contents.Gold, true);
        }

        private void ShowContents(List<ItemStack> items, int gold, bool unlocked)
        {
            int needed = (gold > 0 ? 1 : 0) + items.Count;
            int slotCount = Mathf.Max(MinSlots, Mathf.CeilToInt(needed / 6f) * 6);
            while (_slots.Count < slotCount)
            {
                ItemSlotView view = Instantiate(slotTemplate, grid);
                view.name = "Slot" + _slots.Count;
                view.gameObject.SetActive(true);
                _slots.Add(view);
            }

            int index = 0;
            if (unlocked && gold > 0)
            {
                ItemSlotView goldSlot = _slots[index++];
                goldSlot.gameObject.SetActive(true);
                goldSlot.SetCustom(UiArt.Icon("coin"), gold.ToString(), $"<color=#{UiColors.Hex(UiColors.Gold)}>Złoto</color>", $"{gold} sztuk złota.", UiColors.Gold);
                goldSlot.Clicked = button => { if (button == PointerEventData.InputButton.Left) TakeGold(); };
            }

            foreach (ItemStack stack in items.ToArray())
            {
                if (!unlocked) break;
                ItemSlotView view = _slots[index++];
                view.gameObject.SetActive(true);
                ItemStack captured = stack;
                view.SetItem(stack.Def, stack.Count, null);
                view.Clicked = button => { if (button == PointerEventData.InputButton.Left) Take(captured); };
            }

            for (int i = index; i < _slots.Count; i++)
            {
                ItemSlotView view = _slots[i];
                bool visible = i < slotCount;
                view.gameObject.SetActive(visible);
                view.SetEmpty(null, "");
                view.Clicked = null;
            }
        }

        private void Take(ItemStack stack)
        {
            if (_chest == null || !_chest.Contents.Items.Contains(stack)) return;
            _chest.Contents.Items.Remove(stack);
            Party.GiveItem(stack.Def, stack.Count, _chest.transform.position);
            GameLog.Add($"Wzięto: {stack.Def.Name}" + (stack.Count > 1 ? $" x{stack.Count}" : ""));
            Sfx.Play(SfxId.Pickup);
            Refresh();
        }

        private void TakeGold()
        {
            if (_chest == null || _chest.Contents.Gold <= 0) return;
            int gold = _chest.Contents.Gold;
            _chest.Contents.Gold = 0;
            Party.GiveGold(gold, _chest.transform.position);
            GameLog.Add($"Wzięto: {gold} zł");
            Refresh();
        }

        private void TakeAll()
        {
            if (_chest == null) return;
            TakeGold();
            foreach (ItemStack stack in _chest.Contents.Items.ToArray()) Take(stack);
        }

        private static Unit BestLockpicker()
        {
            return Party.Members()
                .Where(m => m.Stats.IsAlive)
                .OrderByDescending(m => m.Stats.SkillValue(LockSkill))
                .FirstOrDefault();
        }

        private void OnLock()
        {
            if (_chest == null || _busy) return;

            ItemDef key = ItemDb.Get(_chest.KeyItemId);
            if (key != null && Party.CountItem(key.Id) > 0)
            {
                Unlock();
                GameLog.Add($"{_chest.DisplayName}: otwarto kluczem.");
                Refresh();
                statusText.text = "<color=#8fe08f>Klucz pasuje! Zamek ustępuje.</color>";
                return;
            }

            Unit picker = BestLockpicker();
            int bonus = picker != null ? picker.Stats.SkillValue(LockSkill) : 0;
            string who = picker != null ? picker.Stats.Name : "Drużyna";
            _busy = true;
            Refresh();

            Chest chest = _chest;
            DiceRollOverlay.Request($"{who}: otwieranie zamka", LockSkill, bonus, chest.LockDifficulty, success =>
            {
                _busy = false;
                if (_chest != chest) return; // okno zamknięte w międzyczasie

                if (success)
                {
                    Unlock();
                    Party.GiveXp(15, false);
                    GameLog.Add($"{who} otwiera zamek ({chest.DisplayName}).");
                    Refresh();
                    statusText.text = "<color=#8fe08f>Zamek otwarty!</color>";
                }
                else
                {
                    Sfx.Play(SfxId.Error);
                    GameLog.Add($"{who}: nieudana próba otwarcia zamka.");
                    Refresh();
                    statusText.text = "<color=#ff8070>Wytrych ześlizguje się. Spróbuj ponownie.</color>";
                }
            });
        }

        private void Unlock()
        {
            _chest.Unlock();
            _chest.ShowOpen();
            Sfx.Play(SfxId.Unlock);
            Sfx.Play(SfxId.Chest);
        }
    }
}
