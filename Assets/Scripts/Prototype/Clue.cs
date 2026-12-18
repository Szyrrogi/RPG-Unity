using System.Collections.Generic;
using UnityEngine;
using RPG.Combat;
using RPG.Dialogue;
using RPG.Gameplay;

namespace RPG.Prototype
{
    /// Ślad do zbadania (pazury na kłodzie, sierść, odciski w błocie). Gdy postać podejdzie blisko,
    /// otwiera się okno jak w zwykłym dialogu, a kamera przybliża ślad. Ślad z testem (np. Percepcja)
    /// pozwala rzucić tylko raz: po sukcesie albo porażce wynik zostaje na stałe.
    public class Clue : WorldInteractable
    {
        [SerializeField] private string title = "Ślady";
        [SerializeField] [TextArea] private string intro = "";
        [SerializeField] [TextArea] private string discovery = "";
        [SerializeField] private string skill = "";
        [SerializeField] private string skillAction = "Przyjrzyj się uważnie.";
        [SerializeField] private int difficulty = 10;
        [SerializeField] [TextArea] private string failText = "Deszcz rozmył błoto. Cokolwiek tu było, już tego nie odczytasz.";
        [SerializeField] private float noticeRadius = 2.2f;
        [SerializeField] private int xp = 10;
        /// Flaga ustawiana po odkryciu (dla późniejszych dialogów). Porażka ustawia flagę z końcówką "_przeoczone".
        [SerializeField] private string flag = "slad";
        [SerializeField] private bool blocks;
        [SerializeField] private Color accent = new Color(0.85f, 0.72f, 0.5f, 1f);
        /// Sprite'y, które po odkryciu stają się wyraźne (np. ślady stóp przed odkryciem są słabo widoczne).
        [SerializeField] private SpriteRenderer[] reveal = new SpriteRenderer[0];
        [SerializeField] private float hiddenAlpha = 0.6f;

        private DialogueAsset _asset;
        private bool _noticed;
        private bool _revealed;
        private float _nextCheck;

        private string FailFlag => flag + "_przeoczone";
        private bool Found => WorldFlags.Has(flag);
        private bool Failed => WorldFlags.Has(FailFlag);

        public override string Title => Found ? title : "Coś tu jest";

        public override string HoverText => Found
            ? $"<b>{title}</b>\n<color=#c8c8c8>Kliknij, aby przypomnieć sobie, co tu widać</color>"
            : "<b>Coś tu jest</b>\n<color=#c8c8c8>Kliknij, aby się przyjrzeć</color>";

        public override int InteractRange => 2;

        protected override bool BlocksCell => blocks;

        protected override void Start()
        {
            base.Start();
            _asset = BuildDialogue();
            SetRevealAlpha(Found ? 1f : hiddenAlpha);
            _revealed = Found;
        }

        private void Update()
        {
            if (!_revealed && Found)
            {
                _revealed = true;
                SetRevealAlpha(1f);
            }

            if (_noticed || Time.time < _nextCheck) return;
            _nextCheck = Time.time + 0.25f;
            if (Found || Failed)
            {
                _noticed = true;
                return;
            }
            if (DialogueManager.IsOpen || RPG.UI.DiceRollOverlay.IsOpen) return;
            if (CombatManager.Instance != null && CombatManager.Instance.InCombat) return;

            foreach (PartyMember member in FindObjectsByType<PartyMember>(FindObjectsSortMode.None))
            {
                if (member.Stats == null || !member.Stats.IsAlive) continue;
                if (Vector2.Distance(member.transform.position, transform.position) > noticeRadius) continue;
                _noticed = true;
                Open();
                return;
            }
        }

        public override void Interact(PartyMember leader)
        {
            _noticed = true;
            Open();
        }

        private void Open()
        {
            if (DialogueManager.Instance == null || DialogueManager.IsOpen) return;

            // Ślad bez testu: samo przyjrzenie się wystarcza
            if (string.IsNullOrEmpty(skill) && !Found)
            {
                WorldFlags.Set(flag);
                if (xp > 0) Party.GiveXp(xp, true);
                Sfx.Play(SfxId.Pickup, 0.5f);
            }

            _asset.startNodeId = Found ? "found" : Failed ? "lost" : "start";
            DialogueManager.Instance.Open(_asset, accent, transform);
        }

        private DialogueAsset BuildDialogue()
        {
            var asset = ScriptableObject.CreateInstance<DialogueAsset>();
            asset.name = title;
            asset.nodes = new List<DialogueNode>
            {
                Node("found", discovery, flag, Leave()),
                Node("lost", failText, FailFlag, Leave())
            };

            if (string.IsNullOrEmpty(skill))
            {
                asset.nodes.Add(Node("start", discovery, flag, Leave()));
            }
            else
            {
                var check = new DialogueChoice
                {
                    text = skillAction,
                    skill = skill,
                    difficulty = difficulty,
                    nextNodeId = "found",
                    failNodeId = "lost"
                };
                asset.nodes.Add(Node("start", intro, null, check, Leave("Zostaw to na razie.")));
            }
            return asset;
        }

        private DialogueNode Node(string id, string text, string setsFlag, params DialogueChoice[] choices)
        {
            return new DialogueNode
            {
                id = id,
                speaker = title,
                text = text,
                setsFlag = setsFlag,
                choices = new List<DialogueChoice>(choices)
            };
        }

        private static DialogueChoice Leave(string text = "Odejdź.") => new DialogueChoice { text = text, nextNodeId = "" };

        private void SetRevealAlpha(float alpha)
        {
            foreach (SpriteRenderer sr in reveal)
            {
                if (sr == null) continue;
                Color c = sr.color;
                c.a = alpha;
                sr.color = c;
            }
        }
    }
}
