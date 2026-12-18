using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using RPG.Dialogue;
using RPG.Rules;

namespace RPG.Gameplay
{
    /// Dziennik zadań (J): aktywne i ukończone zadania z postępem. Ogłasza nowe i ukończone zadania banerem.
    public class QuestLogUi : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text bodyText;
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;

        public static QuestLogUi Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.panel.activeSelf;

        private void Awake()
        {
            Instance = this;
            panel.SetActive(false);
            openButton.onClick.AddListener(Toggle);
            closeButton.onClick.AddListener(Close);
            QuestLog.Changed += OnQuestChanged;
            Party.Changed += OnPartyChanged;
        }

        private void OnDestroy()
        {
            QuestLog.Changed -= OnQuestChanged;
            Party.Changed -= OnPartyChanged;
        }

        private void Update()
        {
            if (panel.activeSelf && UiInput.TakeEscape())
            {
                Close();
                return;
            }

            if (!DialogueManager.IsOpen && !PauseMenu.IsPaused && Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame)
            {
                Toggle();
            }
        }

        public void Toggle()
        {
            if (panel.activeSelf)
            {
                Close();
                return;
            }
            panel.SetActive(true);
            Sfx.Play(SfxId.Click);
            Refresh();
        }

        public void Close()
        {
            panel.SetActive(false);
        }

        private void OnQuestChanged(Quest quest)
        {
            if (quest.State == QuestState.Active)
            {
                Fx.Banner($"Nowe zadanie: {quest.Title}", new Color(0.95f, 0.85f, 0.5f, 1f), 2.2f);
                Sfx.Play(SfxId.Turn);
            }
            else if (quest.State == QuestState.Completed)
            {
                Fx.Banner($"Zadanie ukończone: {quest.Title}", new Color(0.6f, 1f, 0.6f, 1f), 2.4f);
                Sfx.Play(SfxId.Victory, 0.5f);
            }
            if (panel.activeSelf) Refresh();
        }

        private void OnPartyChanged()
        {
            if (panel.activeSelf) Refresh();
        }

        private void Refresh()
        {
            var sb = new StringBuilder();
            bool any = false;

            foreach (Quest q in QuestLog.All)
            {
                if (q.State != QuestState.Active) continue;
                any = true;
                sb.Append($"<size=24><b><color=#f2cc73>{q.Title}</color></b></size>\n");
                sb.Append($"<color=#d8d2c4>{q.Description}</color>\n");
                string progress = string.IsNullOrEmpty(q.ItemId) ? "" : $"  ({Mathf.Min(Party.CountItem(q.ItemId), q.ItemCount)}/{q.ItemCount})";
                sb.Append($"<color=#9fd0ff>• {q.Objective}{progress}</color>\n\n");
            }

            foreach (Quest q in QuestLog.All)
            {
                if (q.State != QuestState.Completed) continue;
                any = true;
                sb.Append($"<size=20><color=#8a8a8a><b>{q.Title}</b>  (ukończone)</color></size>\n");
                sb.Append($"<color=#8a8a8a>{q.CompletedText}</color>\n\n");
            }

            if (!any) sb.Append("<color=#a0a0a0>Brak zadań. Porozmawiaj z mieszkańcami lasu.</color>");
            bodyText.text = sb.ToString();
        }
    }
}
