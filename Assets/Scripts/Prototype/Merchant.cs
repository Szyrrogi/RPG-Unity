using System.Collections.Generic;
using UnityEngine;
using RPG.Rules;

namespace RPG.Prototype
{
    /// Kupiec: towar i własne złoto. Okno handlu (ShopWindow) otwiera wybór w dialogu z polem `opensShop`.
    /// Sprzedane mu przedmioty trafiają do jego towaru i można je odkupić.
    public class Merchant : MonoBehaviour
    {
        [SerializeField] private string merchantId = "kupiec";
        [SerializeField] private string displayName = "Kupiec";
        [SerializeField] private int gold = 250;
        [SerializeField] private string[] stockIds = new string[0];
        [SerializeField] private int[] stockCounts = new int[0];

        private static readonly List<Merchant> All = new List<Merchant>();

        public string Id => merchantId;
        public string DisplayName => displayName;
        public int Gold { get; set; }
        public readonly List<ItemStack> Stock = new List<ItemStack>();

        private void Awake()
        {
            Gold = gold;
            for (int i = 0; i < stockIds.Length; i++)
            {
                int count = i < stockCounts.Length ? Mathf.Max(1, stockCounts[i]) : 1;
                AddStock(ItemDb.Get(stockIds[i]), count);
            }
        }

        private void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        public static Merchant Find(string id)
        {
            return All.Find(m => m != null && m.merchantId == id);
        }

        public void AddStock(ItemDef def, int count)
        {
            if (def == null || count <= 0) return;
            if (def.Stackable)
            {
                ItemStack existing = Stock.Find(st => st.Def == def);
                if (existing != null) existing.Count += count;
                else Stock.Add(new ItemStack(def, count));
                return;
            }
            for (int i = 0; i < count; i++) Stock.Add(new ItemStack(def, 1));
        }

        /// Zabiera jedną sztukę ze stosu towaru.
        public bool TakeOne(ItemStack stack)
        {
            if (!Stock.Contains(stack)) return false;
            stack.Count--;
            if (stack.Count <= 0) Stock.Remove(stack);
            return true;
        }
    }
}
