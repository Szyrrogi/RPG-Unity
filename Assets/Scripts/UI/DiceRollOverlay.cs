using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using RPG.Gameplay;
using RPG.Rules;

namespace RPG.UI
{
    /// Rzut k20 na test umiejętności (jak w BG3): trudność nad kością, premia, przycisk "Rzuć",
    /// animacja kości i werdykt. Po "Dalej" wywołuje callback z wynikiem.
    [DefaultExecutionOrder(-100)]
    public class DiceRollOverlay : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text dcText;
        [SerializeField] private Text bonusText;
        [SerializeField] private RectTransform die;
        [SerializeField] private Text dieNumber;
        [SerializeField] private Text resultText;
        [SerializeField] private Button rollButton;
        [SerializeField] private Text rollLabel;

        private enum State { Ready, Rolling, Done }

        public static DiceRollOverlay Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.panel.activeSelf;

        private Action<bool> _onDone;
        private int _bonus;
        private int _dc;
        private bool _success;
        private State _state;

        private void Awake()
        {
            Instance = this;
            panel.SetActive(false);
            rollButton.onClick.AddListener(OnButton);
        }

        /// Pokazuje okno rzutu. Bez okna w scenie rzut wykonuje się od razu.
        public static void Request(string title, string skill, int bonus, int dc, Action<bool> onDone)
        {
            if (Instance == null)
            {
                onDone?.Invoke(Dice.D20() + bonus >= dc);
                return;
            }
            Instance.Open(title, skill, bonus, dc, onDone);
        }

        private void Open(string title, string skill, int bonus, int dc, Action<bool> onDone)
        {
            StopAllCoroutines();
            _onDone = onDone;
            _bonus = bonus;
            _dc = dc;
            _state = State.Ready;

            titleText.text = title;
            dcText.text = $"Trudność\n<size=60><b>{dc}</b></size>";
            string sign = bonus >= 0 ? "+" : "-";
            bonusText.text = $"<color=#{UiColors.Hex(UiColors.Gold)}>{sign}{Mathf.Abs(bonus)}</color>  {skill}";
            dieNumber.text = "20";
            dieNumber.color = UiColors.Text;
            resultText.text = "";
            rollLabel.text = "Rzuć";
            rollButton.interactable = true;
            die.localRotation = Quaternion.identity;
            die.localScale = Vector3.one;
            panel.SetActive(true);
            Sfx.Play(SfxId.Click, 0.5f);
        }

        private void Update()
        {
            if (!IsOpen) return;

            UiInput.TakeEscape(); // okno rzutu nie daje się zamknąć Esc (jak w BG3), a Esc nie otwiera pauzy

            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) OnButton();
        }

        private void OnButton()
        {
            if (_state == State.Ready)
            {
                StartCoroutine(Roll());
            }
            else if (_state == State.Done)
            {
                panel.SetActive(false);
                Action<bool> done = _onDone;
                _onDone = null;
                done?.Invoke(_success);
            }
        }

        private IEnumerator Roll()
        {
            _state = State.Rolling;
            rollButton.interactable = false;
            resultText.text = "";
            Sfx.Play(SfxId.Dice);

            const float duration = 0.9f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                die.localRotation = Quaternion.Euler(0f, 0f, (1f - k) * (1f - k) * 720f);
                dieNumber.text = UnityEngine.Random.Range(1, 21).ToString();
                yield return null;
            }

            int roll = Dice.D20();
            int total = roll + _bonus;
            _success = total >= _dc;

            die.localRotation = Quaternion.identity;
            dieNumber.text = roll.ToString();
            dieNumber.color = roll == 20 ? UiColors.Gold : roll == 1 ? UiColors.Failure : UiColors.Text;

            string verdict = _success
                ? $"<color=#{UiColors.Hex(UiColors.Success)}><b>SUKCES</b></color>"
                : $"<color=#{UiColors.Hex(UiColors.Failure)}><b>PORAŻKA</b></color>";
            string sign = _bonus >= 0 ? "+" : "-";
            resultText.text = $"{roll} {sign} {Mathf.Abs(_bonus)} = <b>{total}</b>   (trudność {_dc})\n<size=34>{verdict}</size>";
            Sfx.Play(_success ? SfxId.Coin : SfxId.Error, 0.6f);

            for (float t = 0f; t < 0.18f; t += Time.unscaledDeltaTime)
            {
                die.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, t / 0.18f);
                yield return null;
            }
            die.localScale = Vector3.one;

            _state = State.Done;
            rollLabel.text = "Dalej";
            rollButton.interactable = true;
        }
    }
}
