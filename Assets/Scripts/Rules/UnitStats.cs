using System.Collections.Generic;
using System.Linq;

namespace RPG.Rules
{
    /// Statystyki postaci wg dokumentu zasad: 5 cech, poziom, sprzęt w slotach, plecak, umiejętności i zdolności.
    /// Wartości bojowe (KP, unik, kryt, inicjatywa, ruch) = baza + bonusy założonych przedmiotów.
    public class UnitStats
    {
        public string Name;
        public string ClassName = "";
        public string Race = "";
        public int Level = 1;
        public int Xp;

        public int MaxHp;
        public int Hp;
        public int MaxMana;
        public int Mana;

        // Cechy (dokument: Siła, Zręczność, Witalność, Mądrość, Charyzma)
        public int Strength;
        public int Dexterity;
        public int Vitality;
        public int Wisdom;
        public int Charisma;

        public int BaseArmor;
        public int BaseDodge;
        public int BaseCrit;
        public int BaseInitiative;
        public int BaseMove = 5;
        /// Opanowanie broni, której postać nie ćwiczyła (dodaje się do wyniku ataku). Wrogowie i towarzysze mają tylko to.
        public int Mastery = 2;

        /// Opanowanie konkretnych broni (nazwa broni → poziom), np. z klasy: miecz +2, rapier +2.
        public readonly Dictionary<string, int> WeaponMastery = new Dictionary<string, int>();

        /// Stałe premie do umiejętności z klasy (+3 do dwóch umiejętności). Nie zużywają limitu 1/3.
        public readonly Dictionary<string, int> ClassSkillBonus = new Dictionary<string, int>();

        public int MasteryFor(Weapon weapon)
        {
            if (weapon != null && WeaponMastery.TryGetValue(weapon.Name, out int value)) return value;
            return Mastery;
        }

        /// Kule zaklinacza (czerwone, zielone, niebieskie); null = postać nie używa kul.
        public int[] Orbs;
        public bool UsesOrbs => Orbs != null;
        /// Zaklęcia z kul, które zna postać (id z Rules.Orbs).
        public readonly List<string> KnownOrbSpells = new List<string>();

        /// Ma zdolność bierną o podanym id (np. Riposta, Cios w plecy).
        public bool HasPassive(string id) => Abilities.Any(a => a.IsPassive && a.Id == id);

        /// Broń naturalna (kły) albo broń potwora bez przedmiotu.
        public Weapon NaturalWeapon;

        /// Nagroda za pokonanie (dla wrogów).
        public int XpReward;
        public string LootTable;

        public readonly Dictionary<EquipSlot, ItemDef> Equipped = new Dictionary<EquipSlot, ItemDef>();
        public readonly List<ItemStack> Backpack = new List<ItemStack>();
        public readonly Dictionary<string, int> Skills = new Dictionary<string, int>();
        public readonly List<Ability> Abilities = new List<Ability>();

        public ItemDef ItemIn(EquipSlot slot) => Equipped.TryGetValue(slot, out ItemDef item) ? item : null;

        /// Broń wręcz (slot główny) albo broń naturalna.
        public Weapon Weapon
        {
            get
            {
                ItemDef main = ItemIn(EquipSlot.MainHand);
                if (main != null && main.Weapon != null) return main.Weapon;
                return NaturalWeapon ?? Rules.Weapon.Fists();
            }
        }

        /// Broń dystansowa z osobnego slotu (null, gdy brak).
        public Weapon RangedWeapon
        {
            get
            {
                ItemDef ranged = ItemIn(EquipSlot.Ranged);
                return ranged != null ? ranged.Weapon : null;
            }
        }

        /// Broń użyta na danym dystansie: dystansowa, gdy cel nie stoi obok i jest w jej zasięgu.
        public Weapon WeaponFor(int distance)
        {
            Weapon ranged = RangedWeapon;
            if (distance > 1 && ranged != null && distance <= ranged.Range) return ranged;
            return Weapon;
        }

        public int MaxAttackRange => System.Math.Max(Weapon.Range, RangedWeapon != null ? RangedWeapon.Range : 0);

        /// Cecha dodawana do ataku tą bronią (Siła albo Zręczność).
        public int AttributeFor(Weapon weapon) => weapon.UsesDexterity ? Dexterity : Strength;

        /// Szansa na unik i kryt: baza + umiejętność (1 pkt = 1%) + przedmioty, maks. 40% (dokument zasad).
        public const int MaxPercent = 40;

        public int Armor => BaseArmor + Equipped.Values.Sum(i => i.Armor);
        public int DodgePct => System.Math.Min(MaxPercent, BaseDodge + SkillValue("Unik"));
        public int CritPct => System.Math.Min(MaxPercent, BaseCrit + SkillValue("Kryt"));
        public int Initiative => BaseInitiative + SkillValue("Inicjatywa");
        /// 5 pól (baza) + 1 pole za każde 3 punkty Atletyki + przedmioty.
        public int MoveRange => BaseMove + SkillValue("Atletyka") / 3 + Equipped.Values.Sum(i => i.MoveBonus);

        // ------------------------------------------------------------------ rozwój postaci

        /// Niewydane punkty cech (za awans).
        public int TraitPoints;

        /// Niewydane punkty umiejętności, osobno dla każdej cechy (3 za każdy punkt cechy).
        public readonly int[] SkillPoints = new int[Traits.Count];

        public bool HasUnspentPoints => TraitPoints > 0 || SkillPoints.Any(p => p > 0);

        public int GetTrait(int index)
        {
            switch (index)
            {
                case 0: return Strength;
                case 1: return Dexterity;
                case 2: return Vitality;
                case 3: return Wisdom;
                case 4: return Charisma;
                default: return 0;
            }
        }

        private void AddToTrait(int index, int amount)
        {
            switch (index)
            {
                case 0: Strength += amount; break;
                case 1: Dexterity += amount; break;
                case 2: Vitality += amount; break;
                case 3: Wisdom += amount; break;
                case 4: Charisma += amount; break;
            }
        }

        /// Punkt umiejętności przypisany do postaci (bez premii z przedmiotów).
        public int BaseSkill(string skill) => Skills.TryGetValue(skill, out int v) ? v : 0;

        public bool CanRaiseTrait(int index) => TraitPoints > 0 && index >= 0 && index < Traits.Count && GetTrait(index) < Traits.MaxTraitAt(Level);

        /// Wydaje punkt cechy: cecha +1 i 3 punkty do rozdania między jej umiejętności.
        public bool RaiseTrait(int index)
        {
            if (!CanRaiseTrait(index)) return false;
            TraitPoints--;
            AddToTrait(index, 1);
            SkillPoints[index] += Traits.SkillPointsPerTrait;
            return true;
        }

        /// Limit umiejętności: 1/3 punktów włożonych w jej cechę (Traits.MaxSkillFor).
        public int MaxSkill(string skill)
        {
            int trait = Traits.TraitOf(skill);
            return trait >= 0 ? Traits.MaxSkillFor(GetTrait(trait)) : 0;
        }

        public bool CanRaiseSkill(string skill)
        {
            int trait = Traits.TraitOf(skill);
            return trait >= 0 && SkillPoints[trait] > 0 && BaseSkill(skill) < MaxSkill(skill);
        }

        /// Wydaje punkt umiejętności z puli jej cechy. Kondycja od razu daje HP, Wiedza tajemna manę.
        public bool RaiseSkill(string skill)
        {
            if (!CanRaiseSkill(skill)) return false;
            SkillPoints[Traits.TraitOf(skill)]--;
            Skills[skill] = BaseSkill(skill) + 1;

            if (skill == "Kondycja")
            {
                MaxHp += 1;
                Hp += 1;
            }
            else if (skill == "Wiedza tajemna" && !UsesOrbs)
            {
                MaxMana += 2;
                Mana += 2;
            }
            return true;
        }

        public string ArmorName
        {
            get
            {
                ItemDef armor = ItemIn(EquipSlot.Armor);
                return armor != null ? armor.Name : "Ubranie";
            }
        }

        public bool IsAlive => Hp > 0;
        public int XpToNext => 100 * Level;
        public float CarryCapacity => 30f + 2f * SkillValue("Udźwig");

        public int SkillValue(string skill)
        {
            int value = BaseSkill(skill);
            if (ClassSkillBonus.TryGetValue(skill, out int bonus)) value += bonus;
            foreach (ItemDef item in Equipped.Values)
            {
                if (item.SkillName == skill) value += item.SkillBonus;
            }
            return value;
        }

        /// Stany widoczne na portretach i w karcie postaci.
        public List<string> Conditions()
        {
            var list = new List<string>();
            if (!IsAlive) list.Add("Nieprzytomny");
            else if (Hp * 2 < MaxHp) list.Add("Ranny");
            if (Inventory.Weight(this) > CarryCapacity) list.Add("Przeciążony");
            return list;
        }

        /// Dodaje PD i awansuje (na kolejny poziom potrzeba 100 x obecny poziom). Zwraca liczbę zdobytych poziomów.
        public int AddXp(int amount)
        {
            Xp += amount;
            int gained = 0;
            while (Xp >= XpToNext)
            {
                Xp -= XpToNext;
                Level++;
                gained++;
                TraitPoints += Traits.PointsPerLevel;
                MaxHp += 2 + Vitality;
                Hp = MaxHp;
                if (MaxMana > 0)
                {
                    MaxMana += 1 + Wisdom / 2;
                    Mana = MaxMana;
                }
            }
            return gained;
        }
    }
}
