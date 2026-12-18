using UnityEngine;
using RPG.Gameplay;
using RPG.Rules;

namespace RPG.Prototype
{
    /// Skrzynia z łupem. Może być zamknięta: wtedy otwiera ją klucz albo test Zwinnych dłoni (k20 + umiejętność).
    public class Chest : WorldInteractable
    {
        [SerializeField] private string displayName = "Skrzynia";
        [SerializeField] private string lootTable;
        [SerializeField] private int lockDifficulty;
        [SerializeField] private string keyItemId;
        [SerializeField] private Sprite openSprite;

        private SpriteRenderer _renderer;

        public string DisplayName => displayName;
        public Loot Contents { get; private set; }
        public bool Locked { get; private set; }
        public int LockDifficulty => lockDifficulty;
        public string KeyItemId => keyItemId;

        public override string Title => displayName;

        public override string HoverText
        {
            get
            {
                if (Locked) return $"<b>{displayName}</b>\n<color=#e0a060>Zamknięta (Zwinne dłonie {lockDifficulty})</color>";
                if (Contents != null && Contents.IsEmpty) return $"<b>{displayName}</b>\n<color=#a0a0a0>Pusta</color>";
                return $"<b>{displayName}</b>\n<color=#c8c8c8>Kliknij, aby otworzyć</color>";
            }
        }

        protected override void Start()
        {
            base.Start();
            _renderer = GetComponent<SpriteRenderer>();
            Contents = LootTables.Roll(lootTable);
            Locked = lockDifficulty > 0;
        }

        public override void Interact(PartyMember leader)
        {
            if (LootWindow.Instance != null) LootWindow.Instance.Open(this);
        }

        public void Unlock()
        {
            Locked = false;
        }

        /// Wizualnie otwiera wieko (po pierwszym zajrzeniu do środka).
        public void ShowOpen()
        {
            if (openSprite != null && _renderer != null) _renderer.sprite = openSprite;
        }
    }
}
