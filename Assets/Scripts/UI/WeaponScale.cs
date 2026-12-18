using UnityEngine;
using UnityEngine.UI;
using RPG.Rules;

namespace RPG.UI
{
    /// Pionowa skala broni: liczby 1-20 (1 na dole), komórki w kolorach przedziałów, każdy przedział obrysowany
    /// ramką z kośćmi obrażeń obok. Wyniki poza zasięgiem rzutu (przez premię albo karę) są przygaszone.
    /// W walce służy jako pasek rzutu: SetFill ładuje komórki do wyniku, HighlightBracket podświetla trafiony przedział.
    public class WeaponScale : MonoBehaviour
    {
        public const int Values = 20;

        [SerializeField] private Text titleText;
        [SerializeField] private Text bonusText;
        [SerializeField] private RectTransform body;
        /// Komórki 1-20 (indeks 0 = wynik 1, na dole).
        [SerializeField] private Image[] cells;
        [SerializeField] private Text[] numbers;
        [SerializeField] private Image[] bracketFrames;
        [SerializeField] private Text[] bracketLabels;
        /// Geometria (taka sama, jak ustawił budowniczy sceny).
        [SerializeField] private float cellHeight = 18f;
        [SerializeField] private float cellGap = 2f;
        [SerializeField] private float frameWidth = 44f;
        [SerializeField] private float labelLeft = 50f;

        private static readonly Color Low = new Color(0.55f, 0.2f, 0.16f, 1f);
        private static readonly Color High = new Color(0.95f, 0.75f, 0.3f, 1f);
        private static readonly Color FrameIdle = new Color(0.62f, 0.52f, 0.36f, 0.9f);
        private static readonly Color NumberIdle = new Color(0.85f, 0.82f, 0.76f, 1f);
        private static readonly Color NumberDim = new Color(0.45f, 0.42f, 0.38f, 1f);

        private Weapon _weapon;
        private int _minReach = 1;
        private int _maxReach = Values;
        private readonly Color[] _baseColors = new Color[Values];

        /// Pokazuje broń. `modifier` = premia do wyniku (np. opanowanie + cecha), `damageBonus` = stały dodatek do obrażeń.
        public void Set(Weapon weapon, int modifier, int damageBonus, string title)
        {
            _weapon = weapon;
            if (titleText != null) titleText.text = title ?? "";

            if (weapon == null)
            {
                if (bonusText != null) bonusText.text = "";
                body.gameObject.SetActive(false);
                return;
            }

            body.gameObject.SetActive(true);
            if (bonusText != null)
            {
                string color = modifier >= 0 ? "7fe07f" : "ff6a5a";
                bonusText.text = $"k20 <color=#{color}><b>{(modifier >= 0 ? "+" : "")}{modifier}</b></color>";
            }

            _minReach = Mathf.Clamp(1 + modifier, 1, Values);
            _maxReach = Mathf.Clamp(Values + modifier, 1, Values);

            int count = weapon.Brackets.Count;
            for (int v = 1; v <= Values; v++)
            {
                int b = BracketIndex(v);
                Color shade = Color.Lerp(Low, High, count > 1 ? (float)b / (count - 1) : 1f);
                // Sąsiednie przedziały lekko się różnią jasnością
                if (b % 2 == 1) shade *= 0.85f;
                shade.a = 1f;
                _baseColors[v - 1] = shade;
            }

            for (int i = 0; i < bracketFrames.Length; i++)
            {
                bool used = i < count;
                bracketFrames[i].gameObject.SetActive(used);
                bracketLabels[i].gameObject.SetActive(used);
                if (!used) continue;

                DamageBracket bracket = weapon.Brackets[i];
                float bottom = (bracket.Min - 1) * (cellHeight + cellGap) - 2f;
                float top = bracket.Max * (cellHeight + cellGap) - cellGap + 2f;

                RectTransform frame = bracketFrames[i].rectTransform;
                frame.anchoredPosition = new Vector2(-2f, bottom);
                frame.sizeDelta = new Vector2(frameWidth + 4f, top - bottom);

                RectTransform label = bracketLabels[i].rectTransform;
                label.anchoredPosition = new Vector2(labelLeft, (bottom + top) * 0.5f);
                int min = Mathf.Max(0, bracket.Count + bracket.Bonus + damageBonus);
                int max = bracket.Count * bracket.Sides + bracket.Bonus + damageBonus;
                string dice = bracket.Count == 0 ? bracket.Bonus.ToString() : bracket.Dice();
                bool tall = bracket.Max - bracket.Min >= 1;
                bracketLabels[i].text = tall ? $"<b>{dice}</b>\n<color=#a09a8c>{min}-{max}</color>" : $"<b>{dice}</b> <color=#a09a8c>{min}-{max}</color>";
            }

            SetFill(-1);
            HighlightBracket(-1);
        }

        /// -1: zwykły widok. 0-20: komórki do `value` jasne (pasek rzutu), wyżej ciemne.
        public void SetFill(int value)
        {
            if (_weapon == null) return;
            for (int v = 1; v <= Values; v++)
            {
                bool reachable = v >= _minReach && v <= _maxReach;
                Color c = _baseColors[v - 1];
                if (value < 0)
                {
                    if (!reachable) c = Dim(c, 0.25f);
                }
                else if (v <= value)
                {
                    c = Color.Lerp(c, Color.white, v == value ? 0.55f : 0.15f);
                }
                else
                {
                    c = Dim(c, reachable ? 0.3f : 0.15f);
                }
                cells[v - 1].color = c;

                Text number = numbers[v - 1];
                bool current = value > 0 && v == value;
                number.color = current ? Color.white : reachable ? NumberIdle : NumberDim;
                number.fontStyle = current ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        /// Podświetla przedział, w który wpadł wynik (-1 = żaden).
        public void HighlightBracket(int roll)
        {
            if (_weapon == null) return;
            int hit = roll >= 1 ? BracketIndex(Mathf.Clamp(roll, 1, Values)) : -1;
            for (int i = 0; i < bracketFrames.Length && i < _weapon.Brackets.Count; i++)
            {
                bool lit = i == hit;
                bracketFrames[i].color = lit ? UiColors.Gold : hit >= 0 ? new Color(0.4f, 0.34f, 0.25f, 0.8f) : FrameIdle;
                bracketLabels[i].color = lit ? UiColors.Gold : hit >= 0 ? NumberDim : UiColors.Text;
            }
        }

        private int BracketIndex(int value)
        {
            for (int i = 0; i < _weapon.Brackets.Count; i++)
            {
                DamageBracket b = _weapon.Brackets[i];
                if (value >= b.Min && value <= b.Max) return i;
            }
            return _weapon.Brackets.Count - 1;
        }

        private static Color Dim(Color c, float brightness)
        {
            return new Color(c.r * brightness, c.g * brightness, c.b * brightness, 1f);
        }
    }
}
