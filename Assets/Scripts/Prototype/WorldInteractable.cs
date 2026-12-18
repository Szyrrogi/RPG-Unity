using UnityEngine;

namespace RPG.Prototype
{
    /// Coś w świecie, w co można kliknąć: NPC, skrzynia, przedmiot na ziemi.
    /// Lider podchodzi na odległość InteractRange i wywołuje Interact.
    public abstract class WorldInteractable : MonoBehaviour
    {
        public virtual Vector2Int Cell => IsoWorld.Instance.WorldToCell(transform.position);

        /// Nazwa w bannerze u góry ekranu (jak w BG3).
        public abstract string Title { get; }

        /// Tekst podpowiedzi pod kursorem (rich text).
        public abstract string HoverText { get; }

        public virtual int InteractRange => 1;

        /// Czy obiekt zajmuje komórkę (przeszkoda). Postacie z Unit blokują się same w walce.
        protected virtual bool BlocksCell => true;

        public abstract void Interact(PartyMember leader);

        protected virtual void Start()
        {
            if (BlocksCell && GetComponent<Unit>() == null && IsoWorld.Instance != null)
            {
                IsoWorld.Instance.Map.SetBlocked(Cell, true);
            }
        }
    }
}
