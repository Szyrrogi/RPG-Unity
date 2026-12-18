using System.Collections.Generic;

namespace RPG.Dialogue
{
    /// Flagi świata (wybory w dialogach, postęp). Stan jednej sesji; Reset przywraca początek.
    public static class WorldFlags
    {
        private static readonly HashSet<string> Flags = new HashSet<string>();

        public static void Set(string flag)
        {
            if (!string.IsNullOrEmpty(flag)) Flags.Add(flag);
        }

        public static bool Has(string flag)
        {
            return !string.IsNullOrEmpty(flag) && Flags.Contains(flag);
        }

        public static void Reset()
        {
            Flags.Clear();
        }
    }
}
