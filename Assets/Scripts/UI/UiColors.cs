using UnityEngine;

namespace RPG.UI
{
    /// Paleta interfejsu w stylu BG3 (ciemny brąz, złoto, kolory drużyn i rzadkości).
    public static class UiColors
    {
        public static readonly Color Gold = new Color(0.93f, 0.78f, 0.45f, 1f);
        public static readonly Color GoldDim = new Color(0.62f, 0.5f, 0.3f, 1f);
        public static readonly Color Text = new Color(0.93f, 0.9f, 0.83f, 1f);
        public static readonly Color TextDim = new Color(0.62f, 0.6f, 0.55f, 1f);
        public static readonly Color Party = new Color(0.32f, 0.58f, 0.95f, 1f);
        public static readonly Color Enemy = new Color(0.86f, 0.24f, 0.2f, 1f);
        public static readonly Color Neutral = new Color(0.9f, 0.75f, 0.35f, 1f);
        public static readonly Color Hp = new Color(0.72f, 0.14f, 0.12f, 1f);
        public static readonly Color HpParty = new Color(0.25f, 0.62f, 0.28f, 1f);
        public static readonly Color Action = new Color(0.33f, 0.85f, 0.35f, 1f);
        public static readonly Color ActionSpent = new Color(0.16f, 0.2f, 0.16f, 1f);
        public static readonly Color Mana = new Color(0.45f, 0.65f, 1f, 1f);
        public static readonly Color Success = new Color(0.55f, 0.9f, 0.5f, 1f);
        public static readonly Color Failure = new Color(0.95f, 0.42f, 0.38f, 1f);

        public static Color Rarity(int rarity)
        {
            switch (rarity)
            {
                case 1: return new Color(0.35f, 0.8f, 0.38f, 1f);
                case 2: return new Color(0.32f, 0.58f, 1f, 1f);
                case 3: return new Color(0.72f, 0.42f, 1f, 1f);
                default: return new Color(0.48f, 0.4f, 0.28f, 1f);
            }
        }

        public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }
}
