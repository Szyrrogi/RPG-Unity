using UnityEngine;
using UnityEngine.UI;

namespace RPG.Gameplay
{
    /// Menu pauzy (Esc, gdy nic innego nie jest otwarte): wznów, sterowanie, restart, wyjście.
    /// Wykonuje się po innych oknach, żeby Esc najpierw zamykał okna.
    [DefaultExecutionOrder(1000)]
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private GameObject helpPanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button helpButton;
        [SerializeField] private Button helpBackButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button openButton;

        public static PauseMenu Instance { get; private set; }
        public static bool IsPaused => Instance != null && Instance.panel.activeSelf;

        private void Awake()
        {
            Instance = this;
            panel.SetActive(false);
            helpPanel.SetActive(false);
            resumeButton.onClick.AddListener(Resume);
            helpButton.onClick.AddListener(() => helpPanel.SetActive(true));
            helpBackButton.onClick.AddListener(() => helpPanel.SetActive(false));
            restartButton.onClick.AddListener(GameFlow.Restart);
            quitButton.onClick.AddListener(GameFlow.Quit);
            openButton.onClick.AddListener(Toggle);
        }

        private void Update()
        {
            if (!UiInput.TakeEscape()) return;

            if (panel.activeSelf && helpPanel.activeSelf) helpPanel.SetActive(false);
            else Toggle();
        }

        public void Toggle()
        {
            if (panel.activeSelf) Resume();
            else Pause();
        }

        private void Pause()
        {
            panel.SetActive(true);
            helpPanel.SetActive(false);
            Time.timeScale = 0f;
            Sfx.Play(SfxId.Click);
        }

        private void Resume()
        {
            panel.SetActive(false);
            helpPanel.SetActive(false);
            Time.timeScale = 1f;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }
    }
}
