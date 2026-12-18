using System.Text;
using RPG.Rules;

namespace RPG.UI
{
    /// Teksty podpowiedzi dla przedmiotów, broni i zdolności.
    public static class ItemInfo
    {
        public static string Title(ItemDef def)
        {
            if (def == null) return "";
            return $"<color=#{UiColors.Hex(UiColors.Rarity(def.Rarity))}>{def.Name}</color>";
        }

        public static string Body(ItemDef def, UnitStats owner)
        {
            if (def == null) return "";
            var sb = new StringBuilder();
            sb.Append($"<color=#a09a8c>{def.KindName}  •  {def.RarityName}</color>\n");

            if (def.Weapon != null)
            {
                sb.Append($"\n{WeaponLine(def.Weapon, owner)}\n");
                sb.Append($"<size=14>{def.Weapon.Describe()}</size>\n");
            }

            string bonus = def.BonusText();
            if (!string.IsNullOrEmpty(bonus)) sb.Append($"\n<color=#9fd08f>{bonus}</color>\n");
            if (!string.IsNullOrEmpty(def.Description)) sb.Append($"\n<i><color=#c8c0b0>{def.Description}</color></i>\n");

            sb.Append($"\n<color=#a09a8c>Waga {def.Weight:0.#} kg   Wartość {def.Value} zł</color>");
            return sb.ToString();
        }

        /// "Premia do ataku +5   Obrażenia 2-11 (cięte)".
        public static string WeaponLine(Weapon weapon, UnitStats owner)
        {
            string range = weapon.Range > 1 ? $"   Zasięg {weapon.Range} pól" : "";
            if (owner == null) return $"Obrażenia {MinDamage(weapon, 0)}-{MaxDamage(weapon, 0)} ({weapon.DamageType}){range}";
            int attribute = owner.AttributeFor(weapon);
            return $"Premia do ataku <b>+{AttackBonus(weapon, owner)}</b>   Obrażenia <b>{MinDamage(weapon, attribute)}-{MaxDamage(weapon, attribute)}</b> ({weapon.DamageType}){range}";
        }

        public static int AttackBonus(Weapon weapon, UnitStats owner) => owner.MasteryFor(weapon) + owner.AttributeFor(weapon);

        /// Najmniejsze obrażenia w tabeli broni (premia z cechy: +1 za każde 3 punkty).
        public static int MinDamage(Weapon weapon, int attribute)
        {
            int best = int.MaxValue;
            foreach (DamageBracket b in weapon.Brackets) best = System.Math.Min(best, b.Count + b.Bonus);
            return System.Math.Max(0, (best == int.MaxValue ? 0 : best) + attribute / 3);
        }

        public static int MaxDamage(Weapon weapon, int attribute)
        {
            int best = 0;
            foreach (DamageBracket b in weapon.Brackets) best = System.Math.Max(best, b.Count * b.Sides + b.Bonus);
            return best + attribute / 3;
        }

        public static string AbilityBody(Ability a)
        {
            var sb = new StringBuilder();
            string kind = a.IsPassive ? "Zdolność bierna" : a.IsSpell ? "Zaklęcie" : "Zdolność klasowa";
            sb.Append($"<color=#a09a8c>{kind}</color>\n\n");
            if (!string.IsNullOrEmpty(a.Description)) sb.Append(a.Description);
            if (a.IsPassive) return sb.ToString();
            sb.Append("\n\n");
            if (a.Target == AbilityTarget.Self)
            {
                sb.Append($"<color=#7fe07f>Koszt: {a.ActionCost} akcja</color>");
                if (a.ManaCost > 0) sb.Append($"   <color=#8fb0ff>{a.ManaCost} many</color>");
                return sb.ToString();
            }
            string target = a.Target == AbilityTarget.Enemy ? "wróg" : "sojusznik";
            int range = a.Effect == AbilityEffect.PowerAttack ? 1 : a.Range;
            sb.Append($"<color=#a09a8c>Cel: {target}   Zasięg: {range} pól</color>\n");
            sb.Append($"<color=#7fe07f>Koszt: {a.ActionCost} akcja</color>");
            if (a.ManaCost > 0) sb.Append($"   <color=#8fb0ff>{a.ManaCost} many</color>");
            return sb.ToString();
        }
    }
}
