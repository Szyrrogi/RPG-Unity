using System;
using System.Collections.Generic;

namespace RPG.Rules
{
    public enum QuestState { NotStarted, Active, Completed }

    public class Quest
    {
        public string Id;
        public string Title;
        public string Description;
        public string Objective;
        public string CompletedText;
        /// Opcjonalny licznik przedmiotów (np. 3 kwiaty).
        public string ItemId;
        public int ItemCount;
        public int XpReward;
        public QuestState State;
    }

    /// Dziennik zadań. Stan jest statyczny (jedna sesja gry); Reset przywraca początek.
    public static class QuestLog
    {
        private static readonly List<Quest> Quests = new List<Quest>();

        /// Wywoływane przy starcie lub ukończeniu zadania.
        public static event Action<Quest> Changed;

        static QuestLog()
        {
            Reset();
        }

        public static IReadOnlyList<Quest> All => Quests;

        public static void Reset()
        {
            Quests.Clear();
            Quests.Add(new Quest
            {
                Id = "ksiezycowiec",
                Title = "Kwiaty dla zielarki",
                Description = "Elara potrzebuje trzech kwiatów księżycowca. Rosną na polanie na północnym wschodzie, za starym posągiem.",
                Objective = "Zbierz kwiaty księżycowca i zanieś je Elarze",
                CompletedText = "Elara dostała kwiaty i hojnie zapłaciła.",
                ItemId = "ksiezycowiec",
                ItemCount = 3,
                XpReward = 100
            });
            Quests.Add(new Quest
            {
                Id = "wilki",
                Title = "Wycie w lesie",
                Description = "Z północy dochodzi wycie. Wataha wilków z potężnym przewodnikiem zagraża okolicy.",
                Objective = "Rozbij watahę na północnej polanie",
                CompletedText = "Wataha została rozbita. Las znów jest spokojny.",
                XpReward = 60
            });
            Quests.Add(new Quest
            {
                Id = "myto",
                Title = "Myto na trakcie",
                Description = "Na zachodnim trakcie banda Gorna żąda myta od podróżnych.",
                Objective = "Zapłać, przestrasz albo pokonaj bandę Gorna",
                CompletedText = "Trakt jest wolny.",
                XpReward = 50
            });
            Quests.Add(new Quest
            {
                Id = "niedzwiedz",
                Title = "Bestia z lasu",
                Description = "Bartosz, karczmarz z karczmy Pod Złotym Kuflem, płaci sto złotych za ubicie niedźwiedzia. Bestia ma legowisko w jaskini w lesie na północ od targu i zagryzła już drwala.",
                Objective = "Zabij niedźwiedzia w legowisku na północ od targu i wróć do karczmarza",
                CompletedText = "Niedźwiedź nie żyje, a karczmarz wypłacił nagrodę.",
                XpReward = 120
            });
        }

        public static Quest Get(string id) => Quests.Find(q => q.Id == id);

        public static bool Start(string id)
        {
            Quest q = Get(id);
            if (q == null || q.State != QuestState.NotStarted) return false;
            q.State = QuestState.Active;
            Changed?.Invoke(q);
            return true;
        }

        public static bool Complete(string id)
        {
            Quest q = Get(id);
            if (q == null || q.State == QuestState.Completed) return false;
            q.State = QuestState.Completed;
            Changed?.Invoke(q);
            return true;
        }
    }
}
