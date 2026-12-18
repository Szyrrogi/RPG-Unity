using System.Collections.Generic;
using System.Text;

namespace RPG.Rules
{
    /// Przedział obrażeń broni: dla wyniku ataku w zakresie Min..Max rzuca Count x k(Sides) + Bonus.
    public readonly struct DamageBracket
    {
        public readonly int Min;
        public readonly int Max;
        public readonly int Count;
        public readonly int Sides;
        public readonly int Bonus;

        public DamageBracket(int min, int max, int count, int sides, int bonus)
        {
            Min = min;
            Max = max;
            Count = count;
            Sides = sides;
            Bonus = bonus;
        }

        public string Dice()
        {
            if (Count == 0) return Bonus.ToString();
            return $"{Count}k{Sides}" + (Bonus > 0 ? $"+{Bonus}" : "");
        }
    }

    /// Broń z tabelą przedziałów (wg dokumentu zasad).
    /// Zasięg > 1 to broń dystansowa. Zmęczenie (kolejne ataki w turze) liczy CombatManager.AttackParts.
    public class Weapon
    {
        private readonly DamageBracket[] _brackets;

        public string Name { get; }
        public bool IsLight { get; }
        public bool UsesDexterity { get; }
        public int Range { get; }
        public string DamageType { get; }

        public IReadOnlyList<DamageBracket> Brackets => _brackets;
        public string Attribute => UsesDexterity ? "Zręczność" : "Siła";

        public Weapon(string name, bool isLight, bool usesDexterity, int range, string damageType, params DamageBracket[] brackets)
        {
            Name = name;
            IsLight = isLight;
            UsesDexterity = usesDexterity;
            Range = range;
            DamageType = damageType;
            _brackets = brackets;
        }

        public DamageBracket Lookup(int roll)
        {
            foreach (DamageBracket b in _brackets)
            {
                if (roll >= b.Min && roll <= b.Max) return b;
            }
            return _brackets[_brackets.Length - 1];
        }

        /// Opis tabeli, np. "1-3: 2k4 · 4-12: 2k6".
        public string Describe()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < _brackets.Length; i++)
            {
                DamageBracket b = _brackets[i];
                if (i > 0) sb.Append("  ·  ");
                sb.Append(b.Min == b.Max ? $"{b.Min}" : $"{b.Min}-{b.Max}");
                sb.Append(": ").Append(b.Dice());
            }
            return sb.ToString();
        }

        private static DamageBracket B(int min, int max, int count, int sides, int bonus) => new DamageBracket(min, max, count, sides, bonus);

        public static Weapon Sword() => new Weapon("Miecz", false, false, 1, "cięte",
            B(1, 3, 2, 4, 0), B(4, 12, 2, 6, 0), B(13, 19, 2, 6, 3), B(20, 20, 3, 6, 6));

        public static Weapon Rapier() => new Weapon("Rapier", true, true, 1, "kłute",
            B(1, 3, 1, 6, 0), B(4, 10, 1, 8, 1), B(11, 16, 2, 6, 0), B(17, 19, 2, 6, 2), B(20, 20, 2, 8, 4));

        public static Weapon Hammer() => new Weapon("Młot", false, false, 1, "obuchowe",
            B(1, 2, 1, 4, 0), B(3, 17, 2, 6, 2), B(18, 19, 3, 6, 0), B(20, 20, 3, 6, 4));

        public static Weapon Axe() => new Weapon("Topór", false, false, 1, "cięte",
            B(1, 10, 1, 6, 0), B(11, 19, 3, 6, 0), B(20, 20, 3, 6, 4));

        public static Weapon Dagger() => new Weapon("Nóż", true, true, 1, "kłute",
            B(1, 10, 1, 4, 0), B(11, 19, 1, 4, 2), B(20, 20, 5, 6, 0));

        public static Weapon Staff() => new Weapon("Kostur", false, false, 1, "obuchowe",
            B(1, 8, 1, 4, 0), B(9, 19, 1, 6, 1), B(20, 20, 2, 6, 0));

        public static Weapon Bow() => new Weapon("Łuk", false, true, 7, "kłute",
            B(1, 1, 0, 1, 1), B(2, 7, 1, 6, 0), B(8, 12, 1, 8, 1), B(13, 19, 2, 6, 1), B(20, 20, 3, 6, 3));

        public static Weapon Crossbow() => new Weapon("Kusza", false, true, 6, "kłute",
            B(1, 1, 0, 1, 2), B(2, 7, 1, 8, 0), B(8, 12, 1, 10, 2), B(13, 19, 2, 8, 2), B(20, 20, 3, 8, 4));

        public static Weapon Fists() => new Weapon("Pięści", false, false, 1, "obuchowe",
            B(1, 10, 1, 2, 0), B(11, 20, 1, 4, 0));

        public static Weapon WolfBite() => new Weapon("Kły", false, false, 1, "kłute",
            B(1, 10, 1, 4, 0), B(11, 19, 1, 6, 1), B(20, 20, 3, 6, 0));

        public static Weapon AlphaBite() => new Weapon("Kły alfy", false, false, 1, "kłute",
            B(1, 8, 1, 6, 0), B(9, 18, 2, 6, 0), B(19, 20, 2, 6, 4));

        public static Weapon BearClaws() => new Weapon("Pazury", false, false, 1, "cięte",
            B(1, 5, 1, 6, 1), B(6, 15, 2, 6, 1), B(16, 19, 3, 6, 1), B(20, 20, 4, 6, 4));
    }
}
