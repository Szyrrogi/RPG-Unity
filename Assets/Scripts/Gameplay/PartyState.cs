using System.Collections.Generic;
using RPG.Rules;

namespace RPG.Gameplay
{
    /// Drużyna przenoszona między scenami (z kreatora do wioski, z wioski do karczmy i z powrotem).
    /// Indeks = kolejność w drużynie (PartyMember.Order). Statystyki to te same obiekty, więc HP,
    /// ekwipunek i doświadczenie przechodzą razem z postaciami.
    public static class PartyState
    {
        private static readonly List<UnitStats> Members = new List<UnitStats>();

        public static bool IsSet => Members.Count > 0;
        public static int Count => Members.Count;

        public static void Set(IEnumerable<UnitStats> members)
        {
            Members.Clear();
            Members.AddRange(members);
        }

        /// Zapamiętuje statystyki postaci (np. gdy scenę uruchomiono bez kreatora), żeby przeszły do następnej sceny.
        public static void Remember(int order, UnitStats stats)
        {
            if (order < 0 || stats == null) return;
            while (Members.Count <= order) Members.Add(null);
            if (Members[order] == null) Members[order] = stats;
        }

        /// Statystyki dla miejsca w drużynie albo null (wtedy postać bierze dane z Roster).
        public static UnitStats For(int order) => order >= 0 && order < Members.Count ? Members[order] : null;

        public static void Clear()
        {
            Members.Clear();
        }
    }
}
