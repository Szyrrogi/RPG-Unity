using UnityEngine;

namespace RPG.Rules
{
    /// Rzuty kośćmi: k20 do testów i ataków, kości obrażeń z tabel broni.
    public static class Dice
    {
        public static int Roll(int sides) => Random.Range(1, sides + 1);

        public static int D20() => Roll(20);

        public static int RollDice(int count, int sides)
        {
            int total = 0;
            for (int i = 0; i < count; i++) total += Roll(sides);
            return total;
        }

        /// Procentowa szansa (0-100).
        public static bool Percent(int chance) => Random.Range(0, 100) < chance;
    }
}
