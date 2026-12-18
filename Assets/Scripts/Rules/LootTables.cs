using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RPG.Rules
{
    /// Zawartość łupu: przedmioty i złoto.
    public class Loot
    {
        public readonly List<ItemStack> Items = new List<ItemStack>();
        public int Gold;

        public bool IsEmpty => Gold <= 0 && Items.Count == 0;

        public void Add(string id, int count = 1)
        {
            ItemDef def = ItemDb.Get(id);
            if (def == null || count <= 0) return;

            ItemStack existing = def.Stackable ? Items.FirstOrDefault(s => s.Def == def) : null;
            if (existing != null) existing.Count += count;
            else Items.Add(new ItemStack(def, count));
        }

        public void Merge(Loot other)
        {
            if (other == null) return;
            Gold += other.Gold;
            foreach (ItemStack stack in other.Items) Add(stack.Def.Id, stack.Count);
        }

        public string Describe()
        {
            var parts = new List<string>();
            if (Gold > 0) parts.Add($"{Gold} zł");
            parts.AddRange(Items.Select(s => s.Count > 1 ? $"{s.Def.Name} x{s.Count}" : s.Def.Name));
            return parts.Count > 0 ? string.Join(", ", parts) : "nic";
        }
    }

    /// Tabele łupu dla wrogów i skrzyń.
    public static class LootTables
    {
        public static Loot Roll(string table)
        {
            var loot = new Loot();
            switch (table)
            {
                case "wilk":
                    if (Chance(60)) loot.Add("wilcza_skora");
                    break;
                case "wilk_alfa":
                    loot.Add("wilcza_skora", 2);
                    if (Chance(50)) loot.Add("srebrny_pierscien");
                    break;
                case "niedzwiedz":
                    loot.Add("skora_niedzwiedzia");
                    break;
                case "skrzynia_legowisko":
                    // Rzeczy drwala, którego dopadł niedźwiedź
                    loot.Gold = 35;
                    loot.Add("topor");
                    loot.Add("mikstura_leczenia", 2);
                    loot.Add("rubin");
                    break;
                case "bandyta":
                    loot.Gold = Random.Range(6, 15);
                    if (Chance(35)) loot.Add("mikstura_leczenia");
                    break;
                case "kusznik":
                    loot.Gold = Random.Range(5, 12);
                    if (Chance(30)) loot.Add("kusza");
                    break;
                case "gorn":
                    loot.Gold = Random.Range(30, 45);
                    loot.Add("topor");
                    loot.Add("tarcza_stalowa");
                    break;
                case "skrzynia_obozowisko":
                    loot.Gold = 15;
                    loot.Add("mikstura_leczenia", 2);
                    loot.Add("noz");
                    loot.Add("buty_traperskie");
                    break;
                case "skrzynia_posag":
                    loot.Gold = 25;
                    loot.Add("zardzewialy_klucz");
                    loot.Add("mikstura_many");
                    loot.Add("rekawice_zlodzieja");
                    loot.Add("srebrny_pierscien");
                    break;
                case "skrzynia_wilki":
                    loot.Gold = 40;
                    loot.Add("cwiekowana");
                    loot.Add("plaszcz_lesny");
                    loot.Add("pierscien_ochrony");
                    loot.Add("rubin");
                    loot.Add("mikstura_leczenia");
                    break;
            }
            return loot;
        }

        private static bool Chance(int percent) => Random.Range(0, 100) < percent;
    }
}
