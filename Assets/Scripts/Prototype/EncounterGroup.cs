using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using RPG.Combat;
using RPG.Dialogue;
using RPG.Gameplay;
using RPG.Rules;

namespace RPG.Prototype
{
    /// Grupa wrogów w świecie (dzieci z komponentem Unit). Walka zaczyna się, gdy lider podejdzie bliżej niż
    /// `triggerRadius`, po kliknięciu wroga albo z dialogu. Opcjonalnie herszt zagaduje drużynę z `talkRadius`.
    public class EncounterGroup : MonoBehaviour
    {
        [SerializeField] private string groupId;
        [SerializeField] private int triggerRadius;
        [SerializeField] private int talkRadius;
        [SerializeField] private Interactable speaker;
        [SerializeField] private string completesQuest;
        [SerializeField] private string displayName = "Wrogowie";
        /// Flaga świata ustawiana po rozbiciu grupy (np. do nagrody u zleceniodawcy).
        [SerializeField] private string setsFlag;
        /// Wpis w dzienniku po rozbiciu grupy (np. "Wróć do karczmarza po nagrodę").
        [SerializeField] private string defeatMessage;

        private bool _talked;

        public string GroupId => groupId;
        public string DisplayName => displayName;
        public bool Resolved { get; private set; }

        public List<Unit> AliveMembers()
        {
            return GetComponentsInChildren<Unit>().Where(u => u.Stats != null && u.Stats.IsAlive).ToList();
        }

        public static EncounterGroup Find(string id)
        {
            return FindObjectsByType<EncounterGroup>(FindObjectsSortMode.None).FirstOrDefault(g => g.groupId == id);
        }

        private void Update()
        {
            if (Resolved) return;
            if (CombatManager.Instance == null || CombatManager.Instance.InCombat || DialogueManager.IsOpen || PauseMenu.IsPaused) return;

            PartyMember leader = Party.Leader;
            if (leader == null || leader.Stats == null) return;

            int nearest = int.MaxValue;
            foreach (Unit member in AliveMembers())
            {
                Vector2Int a = member.CurrentCell;
                Vector2Int b = leader.CurrentCell;
                nearest = Mathf.Min(nearest, Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y)));
            }

            if (!_talked && talkRadius > 0 && speaker != null && nearest <= talkRadius)
            {
                _talked = true;
                leader.CancelRoute();
                speaker.Interact(leader);
                return;
            }

            if (triggerRadius > 0 && nearest <= triggerRadius)
            {
                Fx.Banner("Zasadzka!", new Color(1f, 0.4f, 0.3f, 1f));
                CombatManager.Instance.StartEncounter(this);
            }
        }

        /// Wszyscy członkowie polegli: zadanie i wyłączenie rozmów z martwymi.
        public void MarkDefeated()
        {
            Resolve();
        }

        /// Grupa odchodzi bez walki (zapłata, zastraszenie).
        public void Dismiss()
        {
            Resolve();
            foreach (Unit member in GetComponentsInChildren<Unit>()) StartCoroutine(FadeAndDestroy(member));
        }

        private void Resolve()
        {
            if (Resolved) return;
            Resolved = true;
            foreach (WorldInteractable wi in GetComponentsInChildren<WorldInteractable>()) wi.enabled = false;

            WorldFlags.Set(setsFlag);
            if (!string.IsNullOrEmpty(defeatMessage)) RPG.UI.GameLog.Add(defeatMessage);

            if (!string.IsNullOrEmpty(completesQuest) && QuestLog.Complete(completesQuest))
            {
                Quest quest = QuestLog.Get(completesQuest);
                if (quest != null && quest.XpReward > 0) Party.GiveXp(quest.XpReward, false);
            }
        }

        private static IEnumerator FadeAndDestroy(Unit unit)
        {
            if (unit == null) yield break;
            if (unit.Visuals != null) yield return unit.Visuals.FadeOut(0.8f);
            if (unit != null) Destroy(unit.gameObject);
        }
    }
}
