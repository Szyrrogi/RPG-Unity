using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using RPG.Gameplay;
using RPG.Rules;

namespace RPG.UI
{
    /// Scenka wstępu: kolejne kroki (cytat, kadry komiksu, błysk, przebudzenie) pojawiają się po kliknięciu,
    /// spacji albo same po czasie. Kroki z tej samej strony zostają na ekranie, nowa strona wygasza poprzednią.
    /// Na końcu drużyna (ranna po ataku bestii) trafia na mapę.
    public class ComicScreen : MonoBehaviour
    {
        public enum StepSound { None, Thunder, Roar, Hit }

        [SerializeField] private CanvasGroup[] panels = new CanvasGroup[0];
        [SerializeField] private int[] pages = new int[0];
        [SerializeField] private float[] durations = new float[0];
        [SerializeField] private bool[] flashes = new bool[0];
        [SerializeField] private int[] sounds = new int[0];
        [SerializeField] private Image flash;
        [SerializeField] private Button nextButton;
        [SerializeField] private Text nextLabel;
        [SerializeField] private Button skipButton;
        [SerializeField] private float autoAdvance = 6f;
        [SerializeField] private float fadeTime = 0.8f;
        [SerializeField] private string targetScene = GameFlow.VillageScene;
        [SerializeField] private string spawnId = "start";
        /// Ile maksymalnego zdrowia zostaje drużynie po ataku bestii.
        [SerializeField] private float woundedHealth = 0.55f;

        private int _shown;
        private float _timer;
        private bool _leaving;
        private float _flash;

        private void Awake()
        {
            foreach (CanvasGroup panel in panels) panel.alpha = 0f;
            if (flash != null) flash.color = new Color(1f, 1f, 1f, 0f);
            nextButton.onClick.AddListener(Next);
            skipButton.onClick.AddListener(Leave);
        }

        private void Start()
        {
            Next();
        }

        private int PageOf(int step) => step >= 0 && step < pages.Length ? pages[step] : 0;

        private void Update()
        {
            int currentPage = PageOf(_shown - 1);
            for (int i = 0; i < panels.Length; i++)
            {
                float target = i < _shown && PageOf(i) == currentPage ? 1f : 0f;
                panels[i].alpha = Mathf.MoveTowards(panels[i].alpha, target, Time.deltaTime / fadeTime);
            }

            if (flash != null && _flash > 0f)
            {
                _flash = Mathf.Max(0f, _flash - Time.deltaTime * 0.9f);
                flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(_flash));
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) Next();
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Leave();

            if (_shown < panels.Length)
            {
                _timer += Time.deltaTime;
                float hold = _shown - 1 >= 0 && _shown - 1 < durations.Length ? durations[_shown - 1] : autoAdvance;
                if (_timer >= hold) Next();
            }
        }

        private void Next()
        {
            if (_leaving) return;
            _timer = 0f;
            if (_shown < panels.Length)
            {
                int step = _shown;
                _shown++;
                nextLabel.text = _shown < panels.Length ? "Dalej" : "Wstań";
                if (step < flashes.Length && flashes[step]) _flash = 1.15f;
                PlaySound(step < sounds.Length ? (StepSound)sounds[step] : StepSound.None);
                return;
            }
            Leave();
        }

        private static void PlaySound(StepSound sound)
        {
            switch (sound)
            {
                case StepSound.Thunder: Sfx.Play(SfxId.Thunder, 0.9f); break;
                case StepSound.Roar: Sfx.Play(SfxId.Roar, 0.8f); break;
                case StepSound.Hit: Sfx.Play(SfxId.Crit, 0.8f); break;
                default: Sfx.Play(SfxId.Click, 0.25f); break;
            }
        }

        private void Leave()
        {
            if (_leaving) return;
            _leaving = true;
            WoundParty();
            Sfx.Play(SfxId.Click, 0.5f);
            SceneTravel.Go(targetScene, spawnId);
        }

        /// Wszyscy obudzili się poturbowani w błocie.
        private void WoundParty()
        {
            for (int i = 0; i < PartyState.Count; i++)
            {
                UnitStats s = PartyState.For(i);
                if (s == null) continue;
                s.Hp = Mathf.Clamp(Mathf.RoundToInt(s.MaxHp * woundedHealth), 1, s.MaxHp);
            }
        }
    }
}
