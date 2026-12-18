namespace RPG.Rules
{
    /// Statystyki drużyny i bestiariusz (po id; postacie drużyny po imieniu obiektu w scenie).
    /// Cechy drużyny: pula 10 punktów, max 3 w jednej cesze (poziom 1 wg dokumentu).
    /// Umiejętność nie przekracza wartości swojej cechy (1/3 punktów umiejętności z tej cechy).
    public static class Roster
    {
        public static UnitStats Create(string id)
        {
            switch (id)
            {
                case "Bohater":
                {
                    UnitStats s = Make("Bohater", "Fechmistrz", "Półelf", 22, 2, 3, 2, 1, 2);
                    s.BaseDodge = 10;
                    s.BaseCrit = 8;
                    s.BaseInitiative = 5;
                    Equip(s, EquipSlot.MainHand, "rapier");
                    Equip(s, EquipSlot.Armor, "skorznia");
                    s.Skills["Perswazja"] = 2;
                    s.Skills["Handel"] = 2;
                    s.Skills["Zastraszanie"] = 2;
                    s.Skills["Zwinne dłonie"] = 3;
                    s.Skills["Percepcja"] = 1;
                    Inventory.Add(s, ItemDb.Get("mikstura_leczenia"), 2);
                    Inventory.Add(s, ItemDb.Get("tarcza_drewniana"));
                    return s;
                }
                case "Brenn":
                {
                    UnitStats s = Make("Brenn", "Wojownik", "Człowiek", 26, 3, 2, 3, 1, 1);
                    s.BaseDodge = 5;
                    s.BaseCrit = 5;
                    s.BaseInitiative = 4;
                    Equip(s, EquipSlot.MainHand, "miecz");
                    Equip(s, EquipSlot.Armor, "cwiekowana");
                    Equip(s, EquipSlot.Helmet, "helm_skorzany");
                    s.Skills["Zastraszanie"] = 3;
                    s.Skills["Atletyka"] = 3;
                    s.Skills["Udźwig"] = 3;
                    s.Abilities.Add(AbilityDb.PowerStrike());
                    Inventory.Add(s, ItemDb.Get("mikstura_leczenia"));
                    return s;
                }
                case "Sylwa":
                {
                    UnitStats s = Make("Sylwa", "Mag", "Elfka", 16, 1, 2, 2, 3, 2);
                    s.BaseDodge = 5;
                    s.BaseCrit = 3;
                    s.BaseInitiative = 3;
                    s.Mastery = 1;
                    s.MaxMana = 16;
                    s.Mana = 16;
                    Equip(s, EquipSlot.MainHand, "kostur");
                    Equip(s, EquipSlot.Armor, "szaty");
                    s.Skills["Wiedza tajemna"] = 3;
                    s.Skills["Przyroda"] = 2;
                    s.Abilities.Add(AbilityDb.PowerBolt());
                    Inventory.Add(s, ItemDb.Get("mikstura_many"));
                    return s;
                }
                case "Orvin":
                {
                    UnitStats s = Make("Orvin", "Kapłan", "Krasnolud", 22, 3, 1, 2, 3, 1);
                    s.BaseDodge = 5;
                    s.BaseCrit = 4;
                    s.BaseInitiative = 3;
                    s.MaxMana = 14;
                    s.Mana = 14;
                    Equip(s, EquipSlot.MainHand, "mlot");
                    Equip(s, EquipSlot.Armor, "kolczuga");
                    s.Skills["Religia"] = 3;
                    s.Skills["Alchemia i medycyna"] = 2;
                    s.Abilities.Add(AbilityDb.HealWounds());
                    return s;
                }
                case "wilk":
                    return Enemy(Make("Wilk", "Bestia", "Wilk", 12, 3, 3, 2, 1, 0), 1, 5, 3, 3, Weapon.WolfBite(), 30, "wilk", 6);
                case "wilk_alfa":
                    return Enemy(Make("Wilk alfa", "Bestia", "Wilk", 24, 4, 4, 3, 1, 0), 2, 8, 6, 5, Weapon.AlphaBite(), 70, "wilk_alfa", 6);
                case "niedzwiedz":
                    return Enemy(Make("Niedźwiedź", "Bestia", "Niedźwiedź", 55, 6, 2, 5, 1, 0), 2, 3, 6, 2, Weapon.BearClaws(), 150, "niedzwiedz", 5);
                case "bandyta":
                    return Enemy(Make("Bandyta", "Zbój", "Człowiek", 16, 4, 3, 2, 1, 1), 2, 6, 4, 4, Weapon.Sword(), 40, "bandyta", 5);
                case "kusznik":
                    return Enemy(Make("Kusznik", "Zbój", "Człowiek", 12, 2, 4, 2, 1, 1), 1, 6, 4, 4, Weapon.Crossbow(), 40, "kusznik", 5);
                case "gorn":
                    return Enemy(Make("Gorn", "Herszt", "Człowiek", 26, 5, 3, 3, 1, 2), 3, 6, 6, 4, Weapon.Axe(), 90, "gorn", 5);
                default:
                    return Make(id, "", "", 10, 2, 2, 2, 2, 2);
            }
        }

        private static UnitStats Make(string name, string className, string race, int hp, int strength, int dexterity, int vitality, int wisdom, int charisma)
        {
            return new UnitStats
            {
                Name = name,
                ClassName = className,
                Race = race,
                MaxHp = hp,
                Hp = hp,
                Strength = strength,
                Dexterity = dexterity,
                Vitality = vitality,
                Wisdom = wisdom,
                Charisma = charisma
            };
        }

        private static void Equip(UnitStats s, EquipSlot slot, string itemId)
        {
            ItemDef item = ItemDb.Get(itemId);
            if (item != null) s.Equipped[slot] = item;
        }

        private static UnitStats Enemy(UnitStats s, int armor, int dodge, int crit, int initiative, Weapon weapon, int xp, string loot, int moveRange)
        {
            s.BaseArmor = armor;
            s.BaseDodge = dodge;
            s.BaseCrit = crit;
            s.BaseInitiative = initiative;
            s.NaturalWeapon = weapon;
            s.XpReward = xp;
            s.LootTable = loot;
            s.BaseMove = moveRange;
            return s;
        }
    }
}
