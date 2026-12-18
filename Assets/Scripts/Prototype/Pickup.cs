using UnityEngine;
using RPG.Gameplay;
using RPG.Rules;

namespace RPG.Prototype
{
    /// Przedmiot leżący na ziemi (np. kwiat księżycowca). Lider podchodzi i go podnosi.
    public class Pickup : WorldInteractable
    {
        [SerializeField] private string itemId;
        [SerializeField] private int count = 1;

        private ItemDef Def => ItemDb.Get(itemId);

        protected override bool BlocksCell => false;

        public override string Title => Def != null ? Def.Name : itemId;

        public override string HoverText
        {
            get
            {
                ItemDef def = Def;
                string name = def != null ? def.Name : itemId;
                return $"<b>{name}</b>\n<color=#c8c8c8>Kliknij, aby podnieść</color>";
            }
        }

        public override void Interact(PartyMember leader)
        {
            Party.GiveItem(Def, count, transform.position);
            Sfx.Play(SfxId.Pickup);
            Destroy(gameObject);
        }
    }
}
