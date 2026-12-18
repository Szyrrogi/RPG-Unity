namespace RPG.Rules
{
    public enum AbilityEffect
    {
        MagicDamage,
        Heal,
        PowerAttack,
        /// Szał: +3 do wyniku ataku i -2 pancerza na kilka tur.
        Rage,
        /// Oznaczenie zwierzyny: +2 do wyniku ataku łowcy na ten cel do końca walki.
        Mark,
        /// Skupienie: następne zaklęcie kosztuje połowę many.
        Focus,
        /// Tarcza arkany: +3 pancerza na kilka tur.
        ArcaneShield,
        /// Błogosławieństwo: cała drużyna +2 do wyniku ataku na kilka tur.
        Bless,
        /// Obrażenia w obszarze wokół celu (trafia wszystkich w promieniu).
        AreaDamage,
        /// Spowolnienie wszystkich w promieniu wokół celu.
        AreaSlow,
        /// Otwiera panel kul zaklinacza (splatanie albo przetasowanie).
        OrbWeave,
        OrbReshuffle,
        /// Zdolność bierna (działa sama, nie da się jej użyć).
        Passive
    }

    public enum AbilityTarget { Enemy, Ally, Self }

    /// Zdolność bojowa (zaklęcie, modlitwa lub technika). Koszt w manie i akcjach, zasięg w polach.
    public class Ability
    {
        public string Id = "";
        public string Name;
        public string Description;
        /// Klucz ikony (UiArt.Icon).
        public string Icon = "passive";
        public AbilityEffect Effect;
        public AbilityTarget Target;
        public int ManaCost;
        public int ActionCost = 1;
        public int Range = 1;
        public int DiceCount;
        public int DiceSides;
        public int Bonus;
        /// Premia do wyniku ataku (dla technik bronią).
        public int RollBonus;
        /// Czas działania efektu w turach (szał, tarcza, błogosławieństwo, spowolnienie).
        public int Turns;
        /// Typ obrażeń zaklęcia (do opisu w dzienniku).
        public string DamageType = "magiczne";
        /// Spowolnienie celu (połowa ruchu) na tyle tur.
        public int SlowTurns;
        /// Unieruchomienie celu (brak ruchu) na tyle tur.
        public int RootTurns;
        /// Zaklęcie albo modlitwa (moc rośnie z Inteligencją, działa na nie Skupienie).
        public bool IsSpell;
        /// Promień obszaru (Erupcja, Mroźna mgła).
        public int Radius;
        /// Leczenie co turę po zaklęciu (Regeneracja).
        public int RegenPerTurn;
        public int RegenTurns;
        /// Losowy typ obrażeń (Burza żywiołów).
        public bool RandomDamageType;

        public bool IsPassive => Effect == AbilityEffect.Passive;
    }

    /// Zdolności klas, zaklęcia i modlitwy z dokumentu zasad (startowe propozycje).
    public static class AbilityDb
    {
        // ------------------------------------------------------------------ zdolności klasowe

        public const string RiposteId = "riposta";
        public const string BackstabId = "cios_w_plecy";
        public const string FaithAuraId = "aura_wiary";
        public const string ReshuffleId = "przetasowanie";

        public static Ability Riposte() => new Ability
        {
            Id = RiposteId, Name = "Riposta", Icon = "riposte", Effect = AbilityEffect.Passive,
            Description = "Po udanym uniku ataku wręcz fechmistrz od razu kontratakuje za darmo. Raz na turę."
        };

        public static Ability Rage() => new Ability
        {
            Id = "szal", Name = "Szał", Icon = "rage", Effect = AbilityEffect.Rage, Target = AbilityTarget.Self,
            ActionCost = 1, Turns = 3, RollBonus = 3,
            Description = "+3 do wyniku ataku, ale −2 pancerza. Trwa 3 tury."
        };

        public static Ability MarkPrey() => new Ability
        {
            Id = "oznaczenie", Name = "Oznaczenie zwierzyny", Icon = "mark", Effect = AbilityEffect.Mark, Target = AbilityTarget.Enemy,
            ActionCost = 1, Range = 10, RollBonus = 2,
            Description = "Wskazany wróg: +2 do wyniku twoich ataków na niego do końca walki."
        };

        public static Ability Backstab() => new Ability
        {
            Id = BackstabId, Name = "Cios w plecy", Icon = "backstab", Effect = AbilityEffect.Passive, RollBonus = 5,
            Description = "Atak z ukrycia: +5 do wyniku i +15% szansy na krytyk. Działa przy pierwszym ataku w walce " +
                          "oraz na wroga, który stoi obok innego członka drużyny (patrzy w inną stronę)."
        };

        public static Ability Focus() => new Ability
        {
            Id = "skupienie", Name = "Skupienie", Icon = "focus", Effect = AbilityEffect.Focus, Target = AbilityTarget.Self,
            ActionCost = 1,
            Description = "Następne zaklęcie kosztuje połowę many."
        };

        public static Ability Reshuffle() => new Ability
        {
            Id = ReshuffleId, Name = "Przetasowanie", Icon = "reshuffle", Effect = AbilityEffect.OrbReshuffle, Target = AbilityTarget.Self,
            ActionCost = Orbs.ReshuffleActions,
            Description = "Zamienia 2 kule jednego koloru na 1 kulę innego koloru."
        };

        public static Ability OrbWeave() => new Ability
        {
            Id = "splatanie", Name = "Splatanie kul", Icon = "orbs", Effect = AbilityEffect.OrbWeave, Target = AbilityTarget.Self,
            ActionCost = Orbs.CastActions,
            Description = "Ułóż 3 kule w kolejności. Gra sprawdza, które znane zaklęcia pasują: jedno rzuca, z kilku losuje, " +
                          "a gdy nic nie pasuje, splot wybucha (1k6 obrażeń w losowy cel w pobliżu)."
        };

        public static Ability FaithAura() => new Ability
        {
            Id = FaithAuraId, Name = "Aura wiary", Icon = "aura", Effect = AbilityEffect.Passive, Range = 3,
            Description = "Sojusznicy w zasięgu 3 pól mają +10% do Niezłomności (chroni przed strachem i ogłuszeniem)."
        };

        // ------------------------------------------------------------------ mag

        public static Ability PowerBolt() => new Ability
        {
            Id = "pocisk_mocy", Name = "Pocisk mocy", Icon = "bolt", IsSpell = true,
            Description = "1k8+2 obrażeń magicznych, zawsze trafia. Zasięg 7.",
            Effect = AbilityEffect.MagicDamage, Target = AbilityTarget.Enemy,
            ManaCost = 3, ActionCost = 1, Range = 7, DiceCount = 1, DiceSides = 8, Bonus = 2
        };

        public static Ability IceShard() => new Ability
        {
            Id = "lodowy_grot", Name = "Lodowy grot", Icon = "ice", IsSpell = true, DamageType = "zimno",
            Description = "2k8 obrażeń od zimna i spowolnienie (połowa ruchu) na 1 turę. Zasięg 6.",
            Effect = AbilityEffect.MagicDamage, Target = AbilityTarget.Enemy,
            ManaCost = 5, ActionCost = 2, Range = 6, DiceCount = 2, DiceSides = 8, SlowTurns = 1
        };

        public static Ability ArcaneShield() => new Ability
        {
            Id = "tarcza_arkany", Name = "Tarcza arkany", Icon = "arcane_shield", IsSpell = true,
            Description = "+3 pancerza na 2 tury.",
            Effect = AbilityEffect.ArcaneShield, Target = AbilityTarget.Self,
            ManaCost = 4, ActionCost = 1, Turns = 2, Bonus = 3
        };

        // ------------------------------------------------------------------ kapłan

        public static Ability HealWounds() => new Ability
        {
            Id = "leczenie_ran", Name = "Leczenie ran", Icon = "heal", IsSpell = true,
            Description = "Leczy sojusznika o 2k8 HP. Zasięg 4.",
            Effect = AbilityEffect.Heal, Target = AbilityTarget.Ally,
            ManaCost = 4, ActionCost = 2, Range = 4, DiceCount = 2, DiceSides = 8
        };

        public static Ability HolyFlame() => new Ability
        {
            Id = "swiety_plomien", Name = "Święty płomień", Icon = "holy", IsSpell = true, DamageType = "święte",
            Description = "2k6 świętych obrażeń. Zasięg 5.",
            Effect = AbilityEffect.MagicDamage, Target = AbilityTarget.Enemy,
            ManaCost = 5, ActionCost = 2, Range = 5, DiceCount = 2, DiceSides = 6
        };

        public static Ability Blessing() => new Ability
        {
            Id = "blogoslawienstwo", Name = "Błogosławieństwo", Icon = "bless", IsSpell = true,
            Description = "Cała drużyna: +2 do wyniku ataku na 3 tury.",
            Effect = AbilityEffect.Bless, Target = AbilityTarget.Self,
            ManaCost = 6, ActionCost = 2, Turns = 3, RollBonus = 2
        };

        // ------------------------------------------------------------------ inne

        public static Ability PowerStrike() => new Ability
        {
            Id = "potezny_cios", Name = "Potężny cios", Icon = "strike",
            Description = "Atak bronią z +4 do wyniku. Kosztuje 2 akcje.",
            Effect = AbilityEffect.PowerAttack, Target = AbilityTarget.Enemy,
            ManaCost = 0, ActionCost = 2, Range = 1, RollBonus = 4
        };
    }
}
