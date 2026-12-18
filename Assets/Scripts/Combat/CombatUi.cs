using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RPG.Gameplay;
using RPG.Prototype;
using RPG.Rules;
using RPG.UI;

namespace RPG.Combat
{
    /// Interfejs walki w stylu BG3: pasek kolejności tur u góry (karty z portretami, ozdobne końcówki),
    /// rzut ataku jako ładowanie pionowego paska 1-20 broni, napis trybu nad hotbarem i ekran wyniku.
    /// Akcje są w hotbarze (RPG.UI.Hotbar), dziennik w RPG.UI.GameLog.
    public class CombatUi : MonoBehaviour
    {
        [SerializeField] private RectTransform turnBar;
        [SerializeField] private TurnCard cardTemplate;
        [SerializeField] private Text modeText;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultText;
        [SerializeField] private Button finishButton;
        [SerializeField] private GameObject rollPanel;
        [SerializeField] private Text rollTitle;
        [SerializeField] private WeaponScale rollScale;
        [SerializeField] private Text rollDetail;

        /// Czas ładowania paska rzutu na jeden punkt wyniku.
        public const float SecondsPerPoint = 0.08f;

        public Action OnFinish;

        private readonly List<TurnCard> _cards = new List<TurnCard>();
        private Coroutine _hideRoutine;

        private void Awake()
        {
            finishButton.onClick.AddListener(() => OnFinish?.Invoke());
            cardTemplate.gameObject.SetActive(false);
            Show(false);
        }

        /// Pokazuje lub chowa cały interfejs walki (dzieci kanwy).
        public void Show(bool visible)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                transform.GetChild(i).gameObject.SetActive(visible);
            }

            if (visible)
            {
                resultPanel.SetActive(false);
                rollPanel.SetActive(false);
                modeText.text = "";
            }
        }

        /// Kolejka tur: pierwsza karta to aktywna postać (powiększona, biała ramka, trójkąt).
        public void RefreshQueue(IList<Unit> queue, Unit active)
        {
            while (_cards.Count < queue.Count)
            {
                TurnCard card = Instantiate(cardTemplate, turnBar);
                card.name = "Karta" + _cards.Count;
                _cards.Add(card);
            }

            for (int i = 0; i < _cards.Count; i++)
            {
                TurnCard card = _cards[i];
                bool used = i < queue.Count && queue[i] != null && queue[i].Stats != null;
                if (card.gameObject.activeSelf != used) card.gameObject.SetActive(used);
                if (used) card.Set(queue[i], i == 0 && queue[i] == active);
            }

            // Ozdobne końcówki (pierwsze i ostatnie dziecko paska) zostają na brzegach
            Transform first = turnBar.Find("KoncowkaLewa");
            Transform last = turnBar.Find("KoncowkaPrawa");
            if (first != null) first.SetAsFirstSibling();
            if (last != null) last.SetAsLastSibling();
        }

        public void SetMode(string text)
        {
            modeText.text = string.IsNullOrEmpty(text) ? "" : $"{text}   <color=#a09a8c><size=16>(PPM / Esc: anuluj)</size></color>";
        }

        /// Rzut ataku jako ładowanie pionowego paska 1-20 broni: pasek rośnie do wyniku ze stałą prędkością
        /// (0.08 s na punkt: 20 → 1.6 s, 10 → 0.8 s, 1 → prawie od razu), potem świeci trafiony przedział obrażeń.
        public IEnumerator PlayRoll(string title, Weapon weapon, int damageBonus, int d20, int modifier, int roll, string detail, bool crit)
        {
            if (_hideRoutine != null)
            {
                StopCoroutine(_hideRoutine);
                _hideRoutine = null;
            }

            rollPanel.SetActive(true);
            rollTitle.text = title;
            rollDetail.text = "";
            rollScale.Set(weapon, modifier, damageBonus, weapon.Name);
            rollScale.SetFill(0);
            rollScale.HighlightBracket(-1);

            float duration = Mathf.Max(0.08f, roll * SecondsPerPoint);
            float time = 0f;
            int shown = 0;
            while (time < duration)
            {
                time += Time.deltaTime;
                int value = Mathf.Clamp(Mathf.CeilToInt(roll * Mathf.Clamp01(time / duration)), 1, roll);
                if (value != shown)
                {
                    shown = value;
                    rollScale.SetFill(value);
                    Sfx.Play(SfxId.Click, 0.12f);
                }
                yield return null;
            }

            rollScale.SetFill(roll);
            rollScale.HighlightBracket(roll);
            string mod = modifier >= 0 ? "+" + modifier : modifier.ToString();
            rollDetail.text = $"k20: {d20} {mod} = <b><size=24>{roll}</size></b>\n{detail}" +
                              (crit ? "\n<color=#f2cc73><b>KRYTYK! Podwójne kości</b></color>" : "");

            yield return new WaitForSeconds(0.35f);
            _hideRoutine = StartCoroutine(HideRollLater(1.8f));
        }

        private IEnumerator HideRollLater(float delay)
        {
            yield return new WaitForSeconds(delay);
            rollPanel.SetActive(false);
            _hideRoutine = null;
        }
        public void ShowResult(string text, string buttonLabel)
        {
            if (_hideRoutine != null)
            {
                StopCoroutine(_hideRoutine);
                _hideRoutine = null;
            }
            rollPanel.SetActive(false);
            resultText.text = text;
            finishButton.GetComponentInChildren<Text>().text = buttonLabel;
            resultPanel.SetActive(true);
        }
    }
}
