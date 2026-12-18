using UnityEngine;
using RPG.Combat;
using RPG.Gameplay;

namespace RPG.Prototype
{
    /// Drzwi do innej sceny (wejście do karczmy, wyjście na wioskę). Lider podchodzi i przechodzi.
    public class SceneDoor : WorldInteractable
    {
        [SerializeField] private string title = "Drzwi";
        [SerializeField] private string actionText = "Kliknij, aby wejść";
        [SerializeField] private string targetScene;
        [SerializeField] private string spawnId;

        public override string Title => title;

        public override string HoverText => $"<b>{title}</b>\n<color=#c8c8c8>{actionText}</color>";

        public override void Interact(PartyMember leader)
        {
            if (CombatManager.Instance != null && CombatManager.Instance.InCombat) return;
            if (string.IsNullOrEmpty(targetScene)) return;
            Sfx.Play(SfxId.Click, 0.5f);
            SceneTravel.Go(targetScene, spawnId);
        }
    }
}
