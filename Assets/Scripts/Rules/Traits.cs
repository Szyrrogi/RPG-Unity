namespace RPG.Rules
{
    /// Cechy i umiejętności pod nimi (dokument zasad, rozdział "Cechy i umiejętności").
    /// Każdy punkt cechy daje 3 punkty do rozdania między umiejętności tej cechy.
    /// Pula cech: 10 na 1. poziomie, potem wg tabeli z dokumentu (18 na 5., 28 na 10.), czyli +2 na poziom.
    /// Żadna cecha nie może przekroczyć 1/3 puli (w dół).
    public static class Traits
    {
        public const int Count = 5;
        public const int StartingPool = 10;
        public const int PointsPerLevel = 2;
        public const int SkillPointsPerTrait = 3;

        public static readonly string[] Names = { "Siła", "Zręczność", "Witalność", "Mądrość", "Charyzma" };
        public static readonly string[] Short = { "SIŁ", "ZRĘ", "WIT", "MĄD", "CHA" };

        public static readonly string[] Descriptions =
        {
            "Dodaje się do ataku mieczem, młotem i toporem.",
            "Dodaje się do ataku rapierem, nożem, łukiem i kuszą.",
            "Więcej zdrowia z każdym poziomem.",
            "Magia, wiedza i spostrzegawczość.",
            "Rozmowy, handel i dowodzenie."
        };

        public static readonly string[][] Skills =
        {
            new[] { "Krzepa", "Atletyka", "Zastraszanie", "Kryt", "Udźwig" },
            new[] { "Celność", "Unik", "Skradanie się", "Inicjatywa", "Zwinne dłonie" },
            new[] { "Kondycja", "Odporność", "Regeneracja", "Niezłomność", "Koncentracja" },
            new[] { "Inteligencja (AP)", "Wiedza tajemna", "Przyroda", "Alchemia i medycyna", "Religia", "Percepcja" },
            new[] { "Perswazja", "Handel", "Oszustwo", "Występy", "Dowodzenie" }
        };

        public static readonly string[][] SkillDescriptions =
        {
            new[]
            {
                "Obrażenia broni siłowych (miecz, młot, topór).",
                "Szybkość i zasięg ruchu: +1 pole za każde 3 punkty.",
                "Dialogi, zmuszanie wrogów do ucieczki (k20 + punkty).",
                "Szansa na trafienie krytyczne: 1 punkt = 1%, maks. 40%.",
                "Ile postać niesie bez kar: 30 kg + 2 kg za punkt."
            },
            new[]
            {
                "Obrażenia broni zręcznościowych (rapier, nóż, łuk, kusza).",
                "Szansa na całkowite uniknięcie ataku: 1 punkt = 1%, maks. 40%.",
                "Ukrywanie się, atak z ukrycia (test kontra percepcja wroga).",
                "Szybsze wypełnianie paska tury: +1 na tik.",
                "Zamki, pułapki, kradzież kieszonkowa (k20 + punkty)."
            },
            new[]
            {
                "Ilość zdrowia: +1 HP za punkt.",
                "Zakażenia, trucizny, choroby: 2% odporności za punkt.",
                "Przy krótkim odpoczynku odzyskuje 2 HP za punkt.",
                "Strach, ogłuszenie, kontrola umysłu: 2% odporności za punkt.",
                "Rzucanie zaklęć pod presją (k20 + punkty)."
            },
            new[]
            {
                "Siła zaklęć: +3% obrażeń i leczenia za punkt.",
                "Ilość many: +2 many za punkt.",
                "Tropienie, zioła, wiedza o bestiach (k20 + punkty).",
                "Skuteczność mikstur i opatrywania: +3% za punkt.",
                "Dialogi, wiedza o bóstwach i nieumarłych (k20 + punkty).",
                "Pułapki, ukryci wrogowie, sekrety (test kontra skradanie)."
            },
            new[]
            {
                "Przekonywanie w dialogach (k20 + punkty).",
                "Ceny kupna i sprzedaży: 1% lepszej ceny za punkt, maks. 30%.",
                "Kłamstwa i blef w dialogach (k20 + punkty).",
                "Dialogi, zarobek w karczmach.",
                "Premie dla drużyny: +1 inicjatywy drużyny za każde 3 punkty."
            }
        };

        /// Wszystkie umiejętności po kolei (cecha po cesze), np. do list w interfejsie.
        public static int SkillCount
        {
            get
            {
                int count = 0;
                foreach (string[] list in Skills) count += list.Length;
                return count;
            }
        }

        /// Indeks cechy, do której należy umiejętność (-1, gdy nie ma takiej umiejętności).
        public static int TraitOf(string skill)
        {
            for (int t = 0; t < Skills.Length; t++)
            {
                foreach (string name in Skills[t])
                {
                    if (name == skill) return t;
                }
            }
            return -1;
        }

        public static string DescriptionOf(string skill)
        {
            for (int t = 0; t < Skills.Length; t++)
            {
                for (int i = 0; i < Skills[t].Length; i++)
                {
                    if (Skills[t][i] == skill) return SkillDescriptions[t][i];
                }
            }
            return "";
        }

        /// Łączna pula punktów cech na danym poziomie.
        public static int PoolAt(int level) => StartingPool + PointsPerLevel * (level - 1);

        /// Najwyższa dozwolona wartość jednej cechy na danym poziomie (1/3 puli, w dół).
        public static int MaxTraitAt(int level) => PoolAt(level) / 3;

        /// Najwyższa wartość umiejętności: 1/3 wszystkich punktów umiejętności, jakie daje jej cecha
        /// (cecha × 3 / 3, czyli tyle, ile wynosi cecha). Np. Siła 3 → maks. 3 w Krzepie.
        public static int MaxSkillFor(int traitValue) => traitValue * SkillPointsPerTrait / 3;
    }
}
