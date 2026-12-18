using System;
using System.Collections.Generic;
using System.Linq;

namespace RPG.Rules
{
    public enum OrbColor { Red = 0, Green = 1, Blue = 2 }

    /// Zaklęcie zaklinacza: zamiast many ma wymogi co do kolejności 3 kul (dokument zasad, „Zaklinacz”).
    public class OrbSpell
    {
        public string Id;
        public string Name;
        /// Wymogi zapisane po ludzku, np. „slot 1 czerwony, slot 2 czerwony”.
        public string Requirement;
        public Func<OrbColor[], bool> Matches;
        public Func<Ability> MakeAbility;
    }

    /// Kule zaklinacza: 3 kolory, rzucanie przez ułożenie 3 kul w kolejności, przetasowanie, odnawianie.
    public static class Orbs
    {
        public const int Count = 3;
        public const int SequenceLength = 3;
        /// Rzucenie czaru z kul kosztuje 2 akcje, przetasowanie 1.
        public const int CastActions = 2;
        public const int ReshuffleActions = 1;

        public static readonly string[] Names = { "czerwona", "zielona", "niebieska" };
        public static readonly string[] Short = { "C", "Z", "N" };

        /// Start: 5 kul każdego koloru, co 4 poziomy +1 (poziom 20: 10).
        public static int MaxPerColor(int level) => 5 + level / 4;

        /// Zaklęcia z dokumentu. Zaklinacz zna tylko część z nich (UnitStats.KnownOrbSpells).
        public static readonly OrbSpell[] All =
        {
            new OrbSpell
            {
                Id = "plomienny_bicz", Name = "Płomienny bicz", Requirement = "slot 1 czerwony, slot 2 czerwony",
                Matches = s => s[0] == OrbColor.Red && s[1] == OrbColor.Red,
                MakeAbility = () => new Ability
                {
                    Id = "plomienny_bicz", Name = "Płomienny bicz", Icon = "fire", IsSpell = true, DamageType = "ogień",
                    Description = "2k8 obrażeń od ognia w jeden cel.",
                    Effect = AbilityEffect.MagicDamage, Target = AbilityTarget.Enemy, Range = 5, DiceCount = 2, DiceSides = 8
                }
            },
            new OrbSpell
            {
                Id = "erupcja", Name = "Erupcja", Requirement = "slot 3 czerwony",
                Matches = s => s[2] == OrbColor.Red,
                MakeAbility = () => new Ability
                {
                    Id = "erupcja", Name = "Erupcja", Icon = "fire", IsSpell = true, DamageType = "ogień",
                    Description = "1k10 obrażeń od ognia w promieniu 1 pola (trafia też sojuszników).",
                    Effect = AbilityEffect.AreaDamage, Target = AbilityTarget.Enemy, Range = 5, Radius = 1, DiceCount = 1, DiceSides = 10
                }
            },
            new OrbSpell
            {
                Id = "kolce_cierni", Name = "Kolce cierni", Requirement = "slot 2 zielony",
                Matches = s => s[1] == OrbColor.Green,
                MakeAbility = () => new Ability
                {
                    Id = "kolce_cierni", Name = "Kolce cierni", Icon = "thorns", IsSpell = true, DamageType = "kłute",
                    Description = "2k6 kłutych obrażeń i unieruchomienie na 1 turę.",
                    Effect = AbilityEffect.MagicDamage, Target = AbilityTarget.Enemy, Range = 5, DiceCount = 2, DiceSides = 6, RootTurns = 1
                }
            },
            new OrbSpell
            {
                Id = "regeneracja", Name = "Regeneracja", Requirement = "wszystkie zielone",
                Matches = s => s.All(c => c == OrbColor.Green),
                MakeAbility = () => new Ability
                {
                    Id = "regeneracja", Name = "Regeneracja", Icon = "regen", IsSpell = true,
                    Description = "Leczy 3k6 HP, potem +2 HP na początku każdej z 3 kolejnych tur.",
                    Effect = AbilityEffect.Heal, Target = AbilityTarget.Ally, Range = 4, DiceCount = 3, DiceSides = 6,
                    RegenPerTurn = 2, RegenTurns = 3
                }
            },
            new OrbSpell
            {
                Id = "mrozna_mgla", Name = "Mroźna mgła", Requirement = "slot 3 niebieski, slot 1 nie czerwony",
                Matches = s => s[2] == OrbColor.Blue && s[0] != OrbColor.Red,
                MakeAbility = () => new Ability
                {
                    Id = "mrozna_mgla", Name = "Mroźna mgła", Icon = "ice", IsSpell = true, DamageType = "zimno",
                    Description = "Mgła w promieniu 2 pól: spowolnienie (połowa ruchu) na 2 tury. Obejmuje też sojuszników.",
                    Effect = AbilityEffect.AreaSlow, Target = AbilityTarget.Enemy, Range = 6, Radius = 2, SlowTurns = 2
                }
            },
            new OrbSpell
            {
                Id = "burza_zywiolow", Name = "Burza żywiołów", Requirement = "trzy różne kolory",
                Matches = s => s.Distinct().Count() == Count,
                MakeAbility = () => new Ability
                {
                    Id = "burza_zywiolow", Name = "Burza żywiołów", Icon = "bolt", IsSpell = true, RandomDamageType = true,
                    Description = "3k8 obrażeń losowego typu w jeden cel.",
                    Effect = AbilityEffect.MagicDamage, Target = AbilityTarget.Enemy, Range = 6, DiceCount = 3, DiceSides = 8
                }
            }
        };

        /// Typy obrażeń dla losowych efektów (Burza żywiołów, nieudany splot).
        public static readonly string[] RandomTypes = { "ogień", "zimno", "elektryczność", "trucizna", "magiczne" };

        public static OrbSpell Get(string id) => All.FirstOrDefault(s => s.Id == id);

        /// Znane zaklęcia, których wymogi spełnia ta sekwencja (może być kilka naraz, wtedy gra losuje).
        public static List<OrbSpell> Matching(UnitStats stats, OrbColor[] sequence)
        {
            var list = new List<OrbSpell>();
            if (stats == null || sequence == null || sequence.Length != SequenceLength) return list;
            foreach (string id in stats.KnownOrbSpells)
            {
                OrbSpell spell = Get(id);
                if (spell != null && spell.Matches(sequence)) list.Add(spell);
            }
            return list;
        }

        public static string Describe(OrbColor[] sequence) => string.Join("–", sequence.Select(c => Names[(int)c]));

        /// Po walce wraca połowa zużytych kul (w górę).
        public static void RecoverAfterCombat(UnitStats stats)
        {
            if (!stats.UsesOrbs) return;
            int max = MaxPerColor(stats.Level);
            for (int i = 0; i < Count; i++)
            {
                int used = Math.Max(0, max - stats.Orbs[i]);
                stats.Orbs[i] = Math.Min(max, stats.Orbs[i] + (used + 1) / 2);
            }
        }

        /// Po odpoczynku wracają wszystkie kule.
        public static void Refill(UnitStats stats)
        {
            if (!stats.UsesOrbs) return;
            int max = MaxPerColor(stats.Level);
            for (int i = 0; i < Count; i++) stats.Orbs[i] = max;
        }
    }
}
