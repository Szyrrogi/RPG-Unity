using UnityEngine;
using RPG.Dialogue;

namespace RPG.Prototype
{
    /// Postać, z którą można rozmawiać (NPC albo herszt bandy).
    public class Interactable : WorldInteractable
    {
        [SerializeField] private string displayName = "NPC";
        [SerializeField] private DialogueAsset dialogue;
        [SerializeField] private Color portraitColor = new Color(0.3f, 0.5f, 0.8f, 1f);
        /// Z ilu pól można rozmawiać (2 = np. karczmarz za ladą).
        [SerializeField] private int interactRange = 1;

        public string DisplayName => displayName;

        public override int InteractRange => Mathf.Max(1, interactRange);

        public override string Title => displayName;

        public override string HoverText => $"<b>{displayName}</b>\n<color=#c8c8c8>Kliknij, aby porozmawiać</color>";

        public override void Interact(PartyMember leader)
        {
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.Open(dialogue, portraitColor, transform);
            }
        }
    }
}
