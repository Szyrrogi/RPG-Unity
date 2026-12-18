using System.Collections.Generic;
using System.Linq;

namespace RPG.Rules
{
    /// Klasa postaci z kreatora (dokument zasad, „Klasy postaci”): rola, startowe opanowanie broni,
    /// premie +3 do dwóch umiejętności, zdolność klasowa i sprzęt startowy.
    public class HeroClass
    {
        public string Id;
        public string Name;
        public string Role;
        public string Description;
        public int BaseHp;
        public int Mana;
        public int Dodge;
        public int Crit;
        public int Initiative;
        public string MainHand;
        public string Ranged;
        public string Armor;
        public string Helmet;
        public string[] StartItems = new string[0];
        /// Startowe opanowanie broni (nazwa broni → poziom). Inne bronie: 0.
        public Dictionary<string, int> Mastery = new Dictionary<string, int>();
        /// Zaklęcia z kul znane na start (tylko zaklinacz; pusta lista = klasa bez kul).
        public string[] OrbSpells = new string[0];
        public bool UsesOrbs => OrbSpells.Length > 0;
        /// Premie klasy do umiejętności (+3 każda).
        public string[] SkillBonuses = new string[0];
        public System.Func<Ability>[] Abilities = new System.Func<Ability>[0];
        /// Sugerowany rozkład cech (Siła, Zręczność, Witalność, Mądrość, Charyzma), suma 10.
        public int[] SuggestedTraits;
    }

    /// Klasy dostępne w kreatorze i tworzenie bohatera gracza oraz drużyny startowej.
    public static class HeroClasses
    {
        /// Cechy w kreatorze startują od 0, gracz rozdaje całą pulę (10 na poziomie 1).
        public const int MinTrait = 0;
        public static int FreePoints => Traits.StartingPool - MinTrait * Traits.Count;
        public static int MaxTrait => Traits.MaxTraitAt(1);

        /// Premia klasy do każdej z jej dwóch umiejętności.
        public const int ClassSkillBonus = 3;

        public static readonly HeroClass[] All =
        {
            new HeroClass
            {
                Id = "fechmistrz", Name = "Fechmistrz", Role = "technika, pojedynki",
                Description = "Mistrz miecza i rapiera. Unika ciosów i od razu odpowiada ripostą.",
                BaseHp = 22, Dodge = 6, Crit = 4, Initiative = 5,
                MainHand = "miecz", Armor = "skorznia",
                Mastery = new Dictionary<string, int> { { "Miecz", 2 }, { "Rapier", 2 } },
                SkillBonuses = new[] { "Unik", "Kryt" },
                StartItems = new[] { "mikstura_leczenia", "mikstura_leczenia" },
                Abilities = new System.Func<Ability>[] { AbilityDb.Riposte },
                SuggestedTraits = new[] { 3, 3, 2, 1, 1 }
            },
            new HeroClass
            {
                Id = "barbarzynca", Name = "Barbarzyńca", Role = "obrażenia, wytrzymałość",
                Description = "Topór, futro i gniew. W szale bije mocniej, ale odsłania się na ciosy.",
                BaseHp = 26, Dodge = 3, Crit = 5, Initiative = 4,
                MainHand = "topor", Armor = "futro",
                Mastery = new Dictionary<string, int> { { "Topór", 2 }, { "Młot", 2 } },
                SkillBonuses = new[] { "Kondycja", "Zastraszanie" },
                StartItems = new[] { "mikstura_leczenia" },
                Abilities = new System.Func<Ability>[] { AbilityDb.Rage },
                SuggestedTraits = new[] { 3, 1, 3, 1, 2 }
            },
            new HeroClass
            {
                Id = "lowca", Name = "Łowca", Role = "dystans, tropienie",
                Description = "Łucznik i tropiciel. Oznacza zwierzynę i razi ją z daleka; nóż na bliski dystans.",
                BaseHp = 20, Dodge = 6, Crit = 5, Initiative = 6,
                MainHand = "noz", Ranged = "luk", Armor = "skorznia",
                Mastery = new Dictionary<string, int> { { "Łuk", 2 }, { "Kusza", 1 }, { "Nóż", 1 } },
                SkillBonuses = new[] { "Przyroda", "Percepcja" },
                StartItems = new[] { "mikstura_leczenia" },
                Abilities = new System.Func<Ability>[] { AbilityDb.MarkPrey },
                SuggestedTraits = new[] { 1, 3, 2, 3, 1 }
            },
            new HeroClass
            {
                Id = "asasyn", Name = "Asasyn", Role = "skradanie, krytyki",
                Description = "Dwa noże i cień. Najgroźniejszy, gdy wróg patrzy w inną stronę.",
                BaseHp = 18, Dodge = 8, Crit = 7, Initiative = 6,
                MainHand = "noz", Armor = "przeszywanica",
                Mastery = new Dictionary<string, int> { { "Nóż", 3 } },
                SkillBonuses = new[] { "Skradanie się", "Zwinne dłonie" },
                StartItems = new[] { "noz", "mikstura_leczenia" },
                Abilities = new System.Func<Ability>[] { AbilityDb.Backstab },
                SuggestedTraits = new[] { 1, 3, 2, 2, 2 }
            },
            new HeroClass
            {
                Id = "mag", Name = "Mag", Role = "zaklęcia z runami",
                Description = "Kruchy, ale groźny. Zna 3 zaklęcia, a Skupienie pozwala rzucać je taniej.",
                BaseHp = 16, Mana = 16, Dodge = 4, Crit = 3, Initiative = 3,
                MainHand = "kostur", Armor = "szaty",
                Mastery = new Dictionary<string, int> { { "Kostur", 1 } },
                SkillBonuses = new[] { "Wiedza tajemna", "Inteligencja (AP)" },
                StartItems = new[] { "mikstura_many", "mikstura_leczenia" },
                Abilities = new System.Func<Ability>[] { AbilityDb.Focus, AbilityDb.PowerBolt, AbilityDb.IceShard, AbilityDb.ArcaneShield },
                SuggestedTraits = new[] { 1, 2, 2, 3, 2 }
            },
            new HeroClass
            {
                Id = "zaklinacz", Name = "Zaklinacz", Role = "kombinacje kul",
                Description = "Nie używa many: rzuca czary, układając 3 kule (czerwone, zielone, niebieskie) w kolejności. " +
                              "Gdy pasuje kilka zaklęć, wychodzi losowe.",
                BaseHp = 18, Dodge = 5, Crit = 3, Initiative = 4,
                MainHand = "noz", Armor = "szaty",
                Mastery = new Dictionary<string, int> { { "Nóż", 1 } },
                SkillBonuses = new[] { "Koncentracja", "Wiedza tajemna" },
                StartItems = new[] { "mikstura_many", "mikstura_leczenia" },
                Abilities = new System.Func<Ability>[] { AbilityDb.Reshuffle, AbilityDb.OrbWeave },
                OrbSpells = new[] { "plomienny_bicz", "kolce_cierni", "regeneracja", "mrozna_mgla" },
                SuggestedTraits = new[] { 1, 2, 3, 3, 1 }
            },
            new HeroClass
            {
                Id = "kaplan", Name = "Kapłan", Role = "leczenie, wsparcie",
                Description = "Młot, kolczuga i 3 modlitwy. Leczy, błogosławi drużynę i pali wrogów świętym ogniem.",
                BaseHp = 22, Mana = 14, Dodge = 3, Crit = 3, Initiative = 3,
                MainHand = "mlot", Armor = "kolczuga",
                Mastery = new Dictionary<string, int> { { "Młot", 2 } },
                SkillBonuses = new[] { "Religia", "Alchemia i medycyna" },
                StartItems = new[] { "mikstura_leczenia" },
                Abilities = new System.Func<Ability>[] { AbilityDb.FaithAura, AbilityDb.HealWounds, AbilityDb.HolyFlame, AbilityDb.Blessing },
                SuggestedTraits = new[] { 2, 1, 2, 3, 2 }
            }
        };

        public static HeroClass Get(string id) => All.FirstOrDefault(c => c.Id == id) ?? All[0];

        /// Zdrowie bohatera: baza klasy, +2 za każdy punkt Witalności powyżej 2.
        public static int HpFor(HeroClass cls, int vitality) => cls.BaseHp + 2 * (vitality - 2);

        /// Bohater gracza z kreatora. Punkty umiejętności (3 za każdy punkt cechy) można rozdać od razu (skills)
        /// albo później w oknie postaci.
        public static UnitStats CreateHero(string name, HeroClass cls, int[] traits, IDictionary<string, int> skills = null)
        {
            var s = new UnitStats
            {
                Name = string.IsNullOrWhiteSpace(name) ? "Bohater" : name.Trim(),
                ClassName = cls.Name,
                Race = "Człowiek",
                Strength = traits[0],
                Dexterity = traits[1],
                Vitality = traits[2],
                Wisdom = traits[3],
                Charisma = traits[4],
                BaseDodge = cls.Dodge,
                BaseCrit = cls.Crit,
                BaseInitiative = cls.Initiative,
                Mastery = 0
            };
            foreach (KeyValuePair<string, int> pair in cls.Mastery) s.WeaponMastery[pair.Key] = pair.Value;
            s.MaxHp = HpFor(cls, traits[2]);
            s.Hp = s.MaxHp;
            s.MaxMana = cls.Mana;
            s.Mana = cls.Mana;
            foreach (string skill in cls.SkillBonuses)
            {
                s.ClassSkillBonus[skill] = ClassSkillBonus;
                // Premie działają jak punkty: Kondycja daje zdrowie, Wiedza tajemna manę
                if (skill == "Kondycja")
                {
                    s.MaxHp += ClassSkillBonus;
                    s.Hp = s.MaxHp;
                }
                else if (skill == "Wiedza tajemna" && !cls.UsesOrbs)
                {
                    s.MaxMana += 2 * ClassSkillBonus;
                    s.Mana = s.MaxMana;
                }
            }

            Equip(s, EquipSlot.MainHand, cls.MainHand);
            Equip(s, EquipSlot.Ranged, cls.Ranged);
            Equip(s, EquipSlot.Armor, cls.Armor);
            Equip(s, EquipSlot.Helmet, cls.Helmet);
            foreach (string id in cls.StartItems)
            {
                ItemDef item = ItemDb.Get(id);
                if (item != null) Inventory.Add(s, item);
            }
            foreach (System.Func<Ability> ability in cls.Abilities) s.Abilities.Add(ability());
            if (cls.UsesOrbs)
            {
                s.Orbs = new int[Orbs.Count];
                Orbs.Refill(s);
                s.KnownOrbSpells.AddRange(cls.OrbSpells);
            }

            for (int i = 0; i < Traits.Count; i++) s.SkillPoints[i] = traits[i] * Traits.SkillPointsPerTrait;
            if (skills != null)
            {
                foreach (KeyValuePair<string, int> pair in skills)
                {
                    for (int n = 0; n < pair.Value; n++) s.RaiseSkill(pair.Key);
                }
            }
            return s;
        }

        /// Drużyna startowa: bohater gracza i dwoje gotowych towarzyszy.
        public static List<UnitStats> StartingParty(UnitStats hero)
        {
            return new List<UnitStats> { hero, Roster.Create("Brenn"), Roster.Create("Sylwa") };
        }

        private static void Equip(UnitStats s, EquipSlot slot, string itemId)
        {
            ItemDef item = ItemDb.Get(itemId);
            if (item != null) s.Equipped[slot] = item;
        }
    }
}
