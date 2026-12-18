using UnityEngine;

namespace RPG.Gameplay
{
    /// Start sceny (przed wszystkimi innymi skryptami): zeruje stan w nowej sesji
    /// i ustawia drużynę w punkcie wejścia, jeśli przyszła z innej sceny (drzwi karczmy).
    [DefaultExecutionOrder(-1000)]
    public class GameSession : MonoBehaviour
    {
        /// Prototyp zawsze zaczyna od zera. Sceny gry (wioska, karczma) zachowują stan między sobą.
        [SerializeField] private bool alwaysReset = true;

        private void Awake()
        {
            Time.timeScale = 1f;
            GameFlow.BeginScene(alwaysReset);
            SceneTravel.ApplyArrival();
        }
    }
}
