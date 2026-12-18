using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using RPG.Combat;
using RPG.Prototype;
using RPG.Rules;
using RPG.UI;

namespace RPG.Gameplay
{
    /// Okno handlu: po lewej towar kupca, po prawej plecak wybranej postaci (strzałki zmieniają postać).
    /// LPM albo przeciągnięcie na drugą stronę: kup / sprzedaj jedną sztukę.
    /// Ceny wg umiejętności Handel postaci: 1% lepszej ceny za punkt, maks. 30%.
    /// Kupiec płaci połowę wartości przedmiotu i tylko tyle, ile sam ma złota.
    public class ShopWindow : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text merchantGoldText;
        [SerializeField] private Text partyGoldText;
        [SerializeField] private Text traderText;
        [SerializeField] private Text priceInfoText;
        [SerializeField] private Text statusText;
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private RectTransform stockGrid;
        [SerializeField] private ItemSlotView stockTemplate;
        [SerializeField] private RectTransform bagGrid;
        [SerializeField] private ItemSlotView bagTemplate;

        private const string TradeSkill = "Handel";
        private const int MaxDiscount = 30;
        private const float SellShare = 0.5f;
        private const int Columns = 6;
        private const int MinSlots = 24;
        private const int CloseDistance = 3;

        public static ShopWindow Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance._merchant != null;

        private readonly List<ItemSlotView> _stockSlots = new List<ItemSlotView>();
        private readonly List<ItemSlotView> _bagSlots = new List<ItemSlotView>();
        private Merchant _merchant;
        private Unit _trader;

        private void Awake()
        {
            Instance = this;
            stockTemplate.gameObject.SetActive(false);
            bagTemplate.gameObject.SetActive(false);
            panel.SetActive(false);
            closeButton.onClick.AddListener(Close);
            prevButton.onClick.AddListener(() => CycleTrader(-1));
            nextButton.onClick.AddListener(() => CycleTrader(1));
            Party.Changed += OnPartyChanged;
        }

        private void OnDestroy()
        {
            Party.Changed -= OnPartyChanged;
        }

        private void Update()
        {
            if (_merchant == null || DiceRollOverlay.IsOpen) return;

            if (UiInput.TakeEscape() || (CombatManager.Instance != null && CombatManager.Instance.InCombat))
            {
                Close();
                return;
            }

            PartyMember leader = Party.Leader;
            if (leader != null)
            {
                Vector2Int a = leader.CurrentCell;
                Vector2Int b = IsoWorld.Instance.WorldToCell(_merchant.transform.position);
                if (Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y)) > CloseDistance) Close();
            }
        }

        public void Open(Merchant merchant)
        {
            if (merchant == null) return;
            _merchant = merchant;
            _trader = Party.Leader;
            panel.SetActive(true);
            statusText.text = "";
            Sfx.Play(SfxId.Coin, 0.5f);
            Refresh();
        }

        public void Close()
        {
            _merchant = null;
            panel.SetActive(false);
        }

        // ------------------------------------------------------------------ ceny

        public static int DiscountPercent(UnitStats s) => s != null ? Mathf.Clamp(s.SkillValue(TradeSkill), 0, MaxDiscount) : 0;

        public static int BuyPrice(ItemDef def, UnitStats s)
        {
            if (def == null || def.Value <= 0) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(def.Value * (1f - DiscountPercent(s) / 100f)));
        }

        /// 0 = kupiec tego nie kupi (przedmioty zadań, klucze).
        public static int SellPrice(ItemDef def, UnitStats s)
        {
            if (def == null || def.Value <= 0 || def.Kind == ItemKind.Quest || def.Kind == ItemKind.Key) return 0;
            return Mathf.Max(1, Mathf.FloorToInt(def.Value * SellShare * (1f + DiscountPercent(s) / 100f)));
        }

        // ------------------------------------------------------------------ widok

        private void OnPartyChanged()
        {
            if (IsOpen) Refresh();
        }

        private void Refresh()
        {
            if (_merchant == null) return;
            if (_trader == null || _trader.Stats == null) _trader = Party.Leader;
            UnitStats s = _trader != null ? _trader.Stats : null;

            titleText.text = _merchant.DisplayName;
            merchantGoldText.text = $"Złoto kupca: <color=#f2cc73>{_merchant.Gold} zł</color>";
            partyGoldText.text = $"Złoto drużyny: <color=#f2cc73>{Party.Gold} zł</color>";
            traderText.text = s != null ? s.Name : "-";
            int discount = DiscountPercent(s);
            priceInfoText.text = discount > 0
                ? $"Handel {discount}: kupujesz {discount}% taniej, sprzedajesz {discount}% drożej"
                : "<color=#a09a8c>Handel 0: ceny bez zniżki (1% lepszej ceny za punkt Handlu, maks. 30%)</color>";

            // Towar kupca
            List<ItemStack> stock = _merchant.Stock.ToList();
            EnsureSlots(_stockSlots, stockTemplate, stockGrid, stock.Count);
            for (int i = 0; i < _stockSlots.Count; i++)
            {
                ItemSlotView view = _stockSlots[i];
                ItemStack stack = i < stock.Count ? stock[i] : null;
                if (stack == null)
                {
                    Clear(view);
                    continue;
                }

                int price = BuyPrice(stack.Def, s);
                view.SetItem(stack.Def, stack.Count, s);
                view.SetPrice(Party.Gold >= price ? $"{price} zł" : $"<color=#ff6a5a>{price} zł</color>");
                view.Draggable = true;
                view.Clicked = button => { if (button == PointerEventData.InputButton.Left) Buy(stack); };
                view.DroppedOnSlot = target => { if (_bagSlots.Contains(target)) Buy(stack); };
                view.DroppedOnUnit = null;
            }

            // Plecak postaci (w kolejności pól siatki z ekwipunku)
            List<ItemStack> bag = s != null ? s.Backpack.OrderBy(st => st.GridIndex < 0 ? int.MaxValue : st.GridIndex).ToList() : new List<ItemStack>();
            EnsureSlots(_bagSlots, bagTemplate, bagGrid, bag.Count);
            for (int i = 0; i < _bagSlots.Count; i++)
            {
                ItemSlotView view = _bagSlots[i];
                ItemStack stack = i < bag.Count ? bag[i] : null;
                if (stack == null)
                {
                    Clear(view);
                    continue;
                }

                int price = SellPrice(stack.Def, s);
                view.SetItem(stack.Def, stack.Count, s);
                view.SetPrice(price > 0 ? $"{price} zł" : "<color=#7a7468>-</color>");
                view.Draggable = true;
                view.Clicked = button => { if (button == PointerEventData.InputButton.Left) Sell(stack); };
                view.DroppedOnSlot = target => { if (_stockSlots.Contains(target)) Sell(stack); };
                view.DroppedOnUnit = null;
            }
        }

        private static void Clear(ItemSlotView view)
        {
            view.SetEmpty(null, "");
            view.SetPrice("");
            view.Draggable = false;
            view.Clicked = null;
            view.DroppedOnSlot = null;
            view.DroppedOnUnit = null;
        }

        private static void EnsureSlots(List<ItemSlotView> slots, ItemSlotView template, RectTransform grid, int needed)
        {
            int count = Mathf.Max(MinSlots, Mathf.CeilToInt((needed + 1) / (float)Columns) * Columns);
            while (slots.Count < count)
            {
                ItemSlotView view = Instantiate(template, grid);
                view.name = "Slot" + slots.Count;
                view.gameObject.SetActive(true);
                slots.Add(view);
            }
            for (int i = 0; i < slots.Count; i++)
            {
                bool visible = i < count;
                if (slots[i].gameObject.activeSelf != visible) slots[i].gameObject.SetActive(visible);
            }
        }

        private void CycleTrader(int direction)
        {
            List<Unit> members = Party.Members();
            if (members.Count == 0) return;
            int index = Mathf.Max(0, members.IndexOf(_trader));
            _trader = members[(index + direction + members.Count) % members.Count];
            statusText.text = "";
            Sfx.Play(SfxId.Click, 0.4f);
            Refresh();
        }

        // ------------------------------------------------------------------ kupno i sprzedaż

        private void Buy(ItemStack stack)
        {
            if (_merchant == null || _trader == null || !_merchant.Stock.Contains(stack)) return;
            UnitStats s = _trader.Stats;
            ItemDef def = stack.Def;
            int price = BuyPrice(def, s);

            if (Party.Gold < price)
            {
                statusText.text = $"<color=#ff6a5a>Za mało złota: {def.Name} kosztuje {price} zł.</color>";
                Sfx.Play(SfxId.Error, 0.4f);
                return;
            }

            Party.SpendGold(price);
            _merchant.TakeOne(stack);
            _merchant.Gold += price;
            Inventory.Add(s, def, 1);
            statusText.text = $"<color=#8fe08f>Kupiono: {def.Name} za {price} zł.</color>";
            GameLog.Add($"{s.Name} kupuje: {def.Name} ({price} zł)");
            Sfx.Play(SfxId.Pickup, 0.5f);
            Party.NotifyChanged();
        }

        private void Sell(ItemStack stack)
        {
            if (_merchant == null || _trader == null) return;
            UnitStats s = _trader.Stats;
            if (!s.Backpack.Contains(stack)) return;
            ItemDef def = stack.Def;
            int price = SellPrice(def, s);

            if (price <= 0)
            {
                statusText.text = $"<color=#ff6a5a>Kupiec nie kupi: {def.Name}.</color>";
                Sfx.Play(SfxId.Error, 0.4f);
                return;
            }
            if (_merchant.Gold < price)
            {
                statusText.text = $"<color=#ff6a5a>Kupca nie stać ({_merchant.Gold} zł, a {def.Name} wart {price} zł).</color>";
                Sfx.Play(SfxId.Error, 0.4f);
                return;
            }

            if (stack.Count > 1) stack.Count--;
            else s.Backpack.Remove(stack);
            _merchant.AddStock(def, 1);
            _merchant.Gold -= price;
            Party.GiveGold(price);
            statusText.text = $"<color=#8fe08f>Sprzedano: {def.Name} za {price} zł.</color>";
            GameLog.Add($"{s.Name} sprzedaje: {def.Name} ({price} zł)");
            Party.NotifyChanged();
        }
    }
}
