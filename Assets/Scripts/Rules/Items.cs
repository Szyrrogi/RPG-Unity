using System.Collections.Generic;
using System.Linq;

namespace RPG.Rules
{
    public enum ItemKind { Weapon, Armor, Shield, Helmet, Cloak, Gloves, Boots, Amulet, Ring, Potion, Quest, Valuable, Key }

    /// Sloty sprzętu jak w BG3: broń wręcz, druga ręka (tarcza), broń dystansowa i części stroju.
    public enum EquipSlot { MainHand, OffHand, Ranged, Helmet, Cloak, Armor, Gloves, Boots, Amulet, Ring1, Ring2 }

    /// Definicja przedmiotu (jedna na typ). Egzemplarze w plecaku to ItemStack.
    public class ItemDef
    {
        public string Id;
        public string Name;
        public string Description;
        public ItemKind Kind;
        public float Weight;
        public int Value;
        /// 0 zwykły, 1 niezwykły, 2 rzadki, 3 bardzo rzadki.
        public int Rarity;
        /// Klucz ikony (UiArt.Icon).
        public string Icon;

        public Weapon Weapon;
        public int Armor;
        public int Heal;
        public int Mana;

        public int MoveBonus;
        /// Premia do umiejętności (np. Kryt, Unik, Inicjatywa, Zwinne dłonie). Liczy się w SkillValue,
        /// a przez nią w szansie na kryt, unik i inicjatywie.
        public string SkillName;
        public int SkillBonus;

        public bool Stackable => Kind == ItemKind.Potion || Kind == ItemKind.Quest || Kind == ItemKind.Valuable || Kind == ItemKind.Key;
        public bool IsEquipment => Inventory.SlotFor(this, null).HasValue;

        public string KindName
        {
            get
            {
                switch (Kind)
                {
                    case ItemKind.Weapon: return Weapon != null && Weapon.Range > 1 ? "Broń dystansowa" : "Broń";
                    case ItemKind.Armor: return "Pancerz";
                    case ItemKind.Shield: return "Tarcza";
                    case ItemKind.Helmet: return "Hełm";
                    case ItemKind.Cloak: return "Płaszcz";
                    case ItemKind.Gloves: return "Rękawice";
                    case ItemKind.Boots: return "Buty";
                    case ItemKind.Amulet: return "Amulet";
                    case ItemKind.Ring: return "Pierścień";
                    case ItemKind.Potion: return "Mikstura";
                    case ItemKind.Quest: return "Przedmiot zadania";
                    case ItemKind.Key: return "Klucz";
                    default: return "Kosztowność";
                }
            }
        }

        public string RarityName
        {
            get
            {
                switch (Rarity)
                {
                    case 1: return "Niezwykły";
                    case 2: return "Rzadki";
                    case 3: return "Bardzo rzadki";
                    default: return "Zwykły";
                }
            }
        }

        /// Krótki opis bonusów (np. "+1 KP, +5% unik").
        public string BonusText()
        {
            var parts = new List<string>();
            if (Armor > 0 && Kind != ItemKind.Armor) parts.Add($"+{Armor} KP");
            if (Kind == ItemKind.Armor) parts.Add($"KP {Armor}");

            if (MoveBonus != 0) parts.Add($"+{MoveBonus} pole ruchu");
            if (!string.IsNullOrEmpty(SkillName) && SkillBonus != 0) parts.Add($"+{SkillBonus} {SkillName}");
            if (Heal > 0) parts.Add($"leczy {Heal} HP");
            if (Mana > 0) parts.Add($"+{Mana} many");
            return string.Join(", ", parts);
        }
    }

    public class ItemStack
    {
        public ItemDef Def;
        public int Count;

        /// Pole w siatce plecaka (-1 = pierwsze wolne). Pozwala układać przedmioty dowolnie, z pustymi polami między nimi.
        public int GridIndex = -1;

        public ItemStack(ItemDef def, int count)
        {
            Def = def;
            Count = count;
        }
    }

    /// Baza wszystkich przedmiotów w grze (po id).
    public static class ItemDb
    {
        private static readonly Dictionary<string, ItemDef> Items = new Dictionary<string, ItemDef>();

        static ItemDb()
        {
            AddWeapon("miecz", "Miecz", Rules.Weapon.Sword(), "sword", 3f, 15, 0, "Wyważony miecz. Równe obrażenia w wielu przedziałach.");
            AddWeapon("rapier", "Rapier", Rules.Weapon.Rapier(), "rapier", 1.5f, 20, 0, "Lekka, szybka broń fechmistrza.");
            AddWeapon("mlot", "Młot bojowy", Rules.Weapon.Hammer(), "hammer", 4f, 12, 0, "Pewny środek tabeli obrażeń. Skuteczny na kości.");
            AddWeapon("topor", "Topór", Rules.Weapon.Axe(), "axe", 3.5f, 14, 1, "Słabo albo bardzo mocno.");
            AddWeapon("noz", "Nóż", Rules.Weapon.Dagger(), "dagger", 0.5f, 5, 0, "Słaby, ale wynik 20 bywa zabójczy.");
            AddWeapon("kostur", "Kostur", Rules.Weapon.Staff(), "staff", 2f, 6, 0, "Laska maga. Słaba w walce wręcz.");
            AddWeapon("luk", "Łuk", Rules.Weapon.Bow(), "bow", 1.5f, 25, 0, "Broń dystansowa, zasięg 7 pól. Słabszy od kuszy, ale strzela dalej.");
            AddWeapon("kusza", "Kusza", Rules.Weapon.Crossbow(), "crossbow", 4f, 30, 1, "Broń dystansowa, zasięg 6 pól. Zakłada się w slot dystansowy.");

            AddArmor("szaty", "Szaty", 0, 1f, 2, 0, "Nie chronią przed ciosami.");
            AddArmor("przeszywanica", "Przeszywanica", 1, 4f, 8, 0, "Pikowana kurtka.");
            AddArmor("futro", "Futro", 2, 6f, 10, 0, "Gruba zwierzęca skóra z futrem. Ciepła i całkiem wytrzymała.");
            AddArmor("skorznia", "Skórznia", 2, 7f, 15, 0, "Lekki pancerz skórzany.");
            AddArmor("cwiekowana", "Ćwiekowana skóra", 3, 10f, 30, 1, "Skóra wzmocniona metalowymi ćwiekami.");
            AddArmor("kolczuga", "Kolczuga", 5, 18f, 60, 1, "Ciężka, ale dobrze chroni.");

            Add(new ItemDef { Id = "tarcza_drewniana", Name = "Drewniana tarcza", Kind = ItemKind.Shield, Icon = "shield", Armor = 1, Weight = 5f, Value = 10, Description = "Trzymana w drugiej ręce." });
            Add(new ItemDef { Id = "tarcza_stalowa", Name = "Stalowa tarcza", Kind = ItemKind.Shield, Icon = "shield", Armor = 2, Weight = 8f, Value = 35, Rarity = 1, Description = "Ciężka tarcza z okuciem." });

            Add(new ItemDef { Id = "helm_skorzany", Name = "Skórzany hełm", Kind = ItemKind.Helmet, Icon = "helmet", Armor = 1, Weight = 1.5f, Value = 12, Description = "Prosty hełm z utwardzanej skóry." });
            Add(new ItemDef { Id = "plaszcz_lesny", Name = "Płaszcz leśny", Kind = ItemKind.Cloak, Icon = "cloak", SkillName = "Unik", SkillBonus = 5, Weight = 1f, Value = 40, Rarity = 1, Description = "Zielony płaszcz, który zlewa się z poszyciem." });
            Add(new ItemDef { Id = "rekawice_zlodzieja", Name = "Rękawice złodzieja", Kind = ItemKind.Gloves, Icon = "gloves", SkillName = "Zwinne dłonie", SkillBonus = 2, Weight = 0.3f, Value = 45, Rarity = 1, Description = "Cienkie rękawice z wyczuciem palców." });
            Add(new ItemDef { Id = "buty_traperskie", Name = "Buty traperskie", Kind = ItemKind.Boots, Icon = "boots", MoveBonus = 1, Weight = 1.5f, Value = 30, Rarity = 1, Description = "Wygodne na leśnych ścieżkach." });
            Add(new ItemDef { Id = "amulet_ksiezyca", Name = "Amulet księżyca", Kind = ItemKind.Amulet, Icon = "amulet", SkillName = "Inicjatywa", SkillBonus = 2, Weight = 0.1f, Value = 80, Rarity = 2, Description = "Srebrny amulet zielarki. Wyostrza zmysły." });
            Add(new ItemDef { Id = "srebrny_pierscien", Name = "Srebrny pierścień", Kind = ItemKind.Ring, Icon = "ring", SkillName = "Kryt", SkillBonus = 3, Weight = 0.1f, Value = 25, Rarity = 1, Description = "Zdobiony pierścień." });
            Add(new ItemDef { Id = "pierscien_ochrony", Name = "Pierścień ochrony", Kind = ItemKind.Ring, Icon = "ring", Armor = 1, Weight = 0.1f, Value = 120, Rarity = 2, Description = "Delikatnie mieni się błękitem." });

            Add(new ItemDef { Id = "mikstura_leczenia", Name = "Mikstura leczenia", Kind = ItemKind.Potion, Icon = "potion_red", Heal = 10, Weight = 0.3f, Value = 12, Description = "Czerwony, gęsty płyn." });
            Add(new ItemDef { Id = "mikstura_many", Name = "Mikstura many", Kind = ItemKind.Potion, Icon = "potion_blue", Mana = 8, Weight = 0.3f, Value = 15, Description = "Lśniący, niebieski płyn." });

            Add(new ItemDef { Id = "ksiezycowiec", Name = "Księżycowiec", Kind = ItemKind.Quest, Icon = "flower", Weight = 0.1f, Value = 0, Description = "Srebrzysty kwiat, którego szuka zielarka Elara." });
            Add(new ItemDef { Id = "wilcza_skora", Name = "Wilcza skóra", Kind = ItemKind.Valuable, Icon = "pelt", Weight = 2f, Value = 6, Description = "Można sprzedać kupcowi." });
            Add(new ItemDef { Id = "skora_niedzwiedzia", Name = "Skóra niedźwiedzia", Kind = ItemKind.Valuable, Icon = "pelt", Weight = 8f, Value = 40, Rarity = 1, Description = "Gruba, brunatna skóra. Kupcy dobrze za nią płacą." });
            Add(new ItemDef { Id = "piwo", Name = "Kufel piwa", Kind = ItemKind.Potion, Icon = "potion_red", Heal = 4, Weight = 0.5f, Value = 2, Description = "Ciemne piwo z karczmy Pod Złotym Kuflem. Krzepi ciało." });
            Add(new ItemDef { Id = "rubin",Name = "Rubin", Kind = ItemKind.Valuable, Icon = "gem", Weight = 0.1f, Value = 50, Rarity = 2, Description = "Szlachetny kamień, dużo wart." });
            Add(new ItemDef { Id = "zardzewialy_klucz", Name = "Zardzewiały klucz", Kind = ItemKind.Key, Icon = "key", Weight = 0.1f, Value = 0, Description = "Pasuje do starej skrzyni na polanie." });
        }

        public static ItemDef Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return Items.TryGetValue(id, out ItemDef def) ? def : null;
        }

        private static void Add(ItemDef def) => Items[def.Id] = def;

        private static void AddWeapon(string id, string name, Weapon weapon, string icon, float weight, int value, int rarity, string description)
        {
            Add(new ItemDef { Id = id, Name = name, Kind = ItemKind.Weapon, Weapon = weapon, Icon = icon, Weight = weight, Value = value, Rarity = rarity, Description = description });
        }

        private static void AddArmor(string id, string name, int armor, float weight, int value, int rarity, string description)
        {
            Add(new ItemDef { Id = id, Name = name, Kind = ItemKind.Armor, Armor = armor, Icon = "armor", Weight = weight, Value = value, Rarity = rarity, Description = description });
        }
    }

    /// Operacje na plecaku i sprzęcie postaci.
    public static class Inventory
    {
        public static void Add(UnitStats stats, ItemDef def, int count = 1)
        {
            if (def == null || count <= 0) return;

            if (def.Stackable)
            {
                ItemStack existing = stats.Backpack.FirstOrDefault(s => s.Def == def);
                if (existing != null)
                {
                    existing.Count += count;
                    return;
                }
                stats.Backpack.Add(new ItemStack(def, count));
                return;
            }

            for (int i = 0; i < count; i++) stats.Backpack.Add(new ItemStack(def, 1));
        }

        public static int Count(UnitStats stats, string id)
        {
            return stats.Backpack.Where(s => s.Def.Id == id).Sum(s => s.Count);
        }

        /// Zabiera do `count` sztuk. Zwraca, ile faktycznie zabrano.
        public static int Remove(UnitStats stats, string id, int count)
        {
            int removed = 0;
            for (int i = stats.Backpack.Count - 1; i >= 0 && removed < count; i--)
            {
                ItemStack stack = stats.Backpack[i];
                if (stack.Def.Id != id) continue;

                int take = System.Math.Min(stack.Count, count - removed);
                stack.Count -= take;
                removed += take;
                if (stack.Count <= 0) stats.Backpack.RemoveAt(i);
            }
            return removed;
        }

        public static float Weight(UnitStats stats)
        {
            float total = stats.Backpack.Sum(s => s.Def.Weight * s.Count);
            foreach (ItemDef item in stats.Equipped.Values) total += item.Weight;
            return total;
        }

        /// Slot dla przedmiotu. Pierścień idzie do pierwszego wolnego slotu (stats może być null).
        public static EquipSlot? SlotFor(ItemDef def, UnitStats stats)
        {
            if (def == null) return null;
            switch (def.Kind)
            {
                case ItemKind.Weapon: return def.Weapon != null && def.Weapon.Range > 1 ? EquipSlot.Ranged : EquipSlot.MainHand;
                case ItemKind.Shield: return EquipSlot.OffHand;
                case ItemKind.Armor: return EquipSlot.Armor;
                case ItemKind.Helmet: return EquipSlot.Helmet;
                case ItemKind.Cloak: return EquipSlot.Cloak;
                case ItemKind.Gloves: return EquipSlot.Gloves;
                case ItemKind.Boots: return EquipSlot.Boots;
                case ItemKind.Amulet: return EquipSlot.Amulet;
                case ItemKind.Ring:
                    if (stats != null && stats.Equipped.ContainsKey(EquipSlot.Ring1) && !stats.Equipped.ContainsKey(EquipSlot.Ring2)) return EquipSlot.Ring2;
                    return EquipSlot.Ring1;
                default: return null;
            }
        }

        /// Zakłada przedmiot z plecaka; poprzedni z tego slotu trafia do plecaka.
        public static bool Equip(UnitStats stats, ItemStack stack)
        {
            if (stack == null || !stats.Backpack.Contains(stack)) return false;
            EquipSlot? slot = SlotFor(stack.Def, stats);
            if (!slot.HasValue) return false;

            stats.Backpack.Remove(stack);
            if (stats.Equipped.TryGetValue(slot.Value, out ItemDef previous)) Add(stats, previous);
            stats.Equipped[slot.Value] = stack.Def;
            ClampResources(stats);
            return true;
        }

        /// Czy przedmiot pasuje do slotu (pierścień do obu slotów pierścieni).
        public static bool Fits(ItemDef def, EquipSlot slot)
        {
            EquipSlot? natural = SlotFor(def, null);
            if (!natural.HasValue) return false;
            if (def.Kind == ItemKind.Ring) return slot == EquipSlot.Ring1 || slot == EquipSlot.Ring2;
            return natural.Value == slot;
        }

        /// Zakłada przedmiot z plecaka na wskazany slot (przeciąganie); poprzedni trafia do plecaka.
        public static bool EquipTo(UnitStats stats, ItemStack stack, EquipSlot slot)
        {
            if (stack == null || !stats.Backpack.Contains(stack) || !Fits(stack.Def, slot)) return false;

            stats.Backpack.Remove(stack);
            if (stats.Equipped.TryGetValue(slot, out ItemDef previous)) Add(stats, previous);
            stats.Equipped[slot] = stack.Def;
            ClampResources(stats);
            return true;
        }

        public static void Unequip(UnitStats stats, EquipSlot slot)
        {
            if (!stats.Equipped.TryGetValue(slot, out ItemDef item)) return;
            stats.Equipped.Remove(slot);
            Add(stats, item);
            ClampResources(stats);
        }

        /// Zdejmuje przedmiot i wkłada go do plecaka na wskazane pole siatki (-1 = pierwsze wolne).
        public static void UnequipTo(UnitStats stats, EquipSlot slot, int gridIndex)
        {
            if (!stats.Equipped.TryGetValue(slot, out ItemDef item)) return;
            stats.Equipped.Remove(slot);
            stats.Backpack.Add(new ItemStack(item, 1) { GridIndex = gridIndex });
            ClampResources(stats);
        }

        /// Używa mikstury. Zwraca opis efektu albo null, gdy przedmiotu nie da się użyć.
        public static string Use(UnitStats stats, ItemStack stack)
        {
            if (stack == null || stack.Def.Kind != ItemKind.Potion || !stats.Backpack.Contains(stack)) return null;

            var parts = new List<string>();
            if (stack.Def.Heal > 0)
            {
                int before = stats.Hp;
                stats.Hp = System.Math.Min(stats.MaxHp, stats.Hp + stack.Def.Heal);
                parts.Add($"+{stats.Hp - before} HP");
            }
            if (stack.Def.Mana > 0)
            {
                int before = stats.Mana;
                stats.Mana = System.Math.Min(stats.MaxMana, stats.Mana + stack.Def.Mana);
                parts.Add($"+{stats.Mana - before} many");
            }

            stack.Count--;
            if (stack.Count <= 0) stats.Backpack.Remove(stack);
            return parts.Count > 0 ? string.Join(", ", parts) : "bez efektu";
        }

        private static void ClampResources(UnitStats stats)
        {
            if (stats.Hp > stats.MaxHp) stats.Hp = stats.MaxHp;
            if (stats.Mana > stats.MaxMana) stats.Mana = stats.MaxMana;
        }
    }
}
