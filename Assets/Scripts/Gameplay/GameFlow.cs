using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using RPG.Dialogue;
using RPG.Rules;

namespace RPG.Gameplay
{
    /// Przebieg gry: nowa gra z kreatora, przejścia między scenami, restart i wyjście
    /// oraz zerowanie stanu statycznego (złoto, zadania, flagi).
    public static class GameFlow
    {
        // Sceny gry (kolejność jak w ustawieniach budowania)
        public const string CreatorScene = "KreatorPostaci";
        public const string ComicScene = "Komiks";
        public const string VillageScene = "Wioska";
        public const string TavernScene = "Karczma";

        private static bool _sessionStarted;

        /// Każde wejście w tryb gry (także bez przeładowania domeny) zaczyna od czystej sesji.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _sessionStarted = false;
            PartyState.Clear();
            SceneTravel.Clear();
        }

        public static void ResetState()
        {
            PartyState.Clear();
            Party.Reset();
            QuestLog.Reset();
            WorldFlags.Reset();
            Selection.Reset();
        }

        /// Wywoływane przez GameSession na starcie sceny. Stan zeruje się tylko w nowej sesji
        /// (albo zawsze, gdy scena tego chce, jak prototyp), więc złoto i zadania przechodzą między scenami.
        public static void BeginScene(bool alwaysReset)
        {
            if (alwaysReset || !_sessionStarted) ResetState();
            else Selection.Reset();
            _sessionStarted = true;
        }

        /// Nowa gra z kreatora: czysty stan i gotowa drużyna.
        public static void NewGame(IList<UnitStats> party)
        {
            ResetState();
            PartyState.Set(party);
            _sessionStarted = true;
        }

        public static void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            // W edytorze działa także, gdy scena nie jest jeszcze w ustawieniach budowania
            string path = $"Assets/Scenes/{sceneName}.unity";
            if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path) != null)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            SceneManager.LoadScene(sceneName);
        }

        /// Restart: w scenach gry wraca do kreatora (nowa gra), w prototypie przeładowuje scenę.
        public static void Restart()
        {
            Time.timeScale = 1f;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name == VillageScene || scene.name == TavernScene || scene.name == ComicScene)
            {
                ResetState();
                SceneTravel.Clear();
                _sessionStarted = false;
                LoadScene(CreatorScene);
                return;
            }

            ResetState();
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }

        public static void Quit()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
