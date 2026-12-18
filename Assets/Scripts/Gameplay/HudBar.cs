using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using RPG.Combat;
using RPG.Dialogue;
using RPG.Prototype;
using RPG.Rules;
using RPG.UI;

namespace RPG.Gameplay
{
    /// Okrągły przycisk w prawym dolnym rogu (jak w BG3): w walce "Koniec tury" z turkusową obwódką,
    /// poza walką "Odpoczynek" przy ognisku. Do tego złoto drużyny. Skróty: Spacja (koniec tury), R (odpoczynek).
    public class HudBar : MonoBehaviour
    {
        [SerializeField] private Button cornerButton;
        [SerializeField] private Image cornerIcon;
        [SerializeField] private Image cornerRing;
        [SerializeField] private Text cornerLabel;
        [SerializeField] private Sprite restIcon;
        [SerializeField] private Sprite endTurnIcon;
        [SerializeField] private Sprite goldRing;
        [SerializeField] private Sprite tealRing;
        [SerializeField] private Text goldText;

        private bool _combatLook;
        private bool _initialized;

        private void Awake()
        {
            cornerButton.onClick.AddListener(OnCorner);
        }

        private void Update()
        {
            CombatManager cm = CombatManager.Instance;
            bool combat = cm != null && cm.InCombat;
            if (!_initialized || combat != _combatLook)
            {
                _initialized = true;
                _combatLook = combat;
                cornerIcon.sprite = combat ? endTurnIcon : restIcon;
                cornerRing.sprite = combat ? tealRing : goldRing;
                cornerLabel.text = combat ? "Koniec tury" : "Odpoczynek";
            }

            cornerButton.interactable = combat ? cm.IsPlayerTurn : true;
            if (combat && cm.IsPlayerTurn)
            {
                // Turkusowa obwódka pulsuje, gdy gracz ma turę
                float pulse = 0.75f + Mathf.Sin(Time.unscaledTime * 4f) * 0.25f;
                cornerRing.color = new Color(1f, 1f, 1f, pulse);
            }
            else
            {
                cornerRing.color = Color.white;
            }

            goldText.text = Party.Gold.ToString();

            bool blocked = DialogueManager.IsOpen || PauseMenu.IsPaused || DiceRollOverlay.IsOpen || InventoryWindow.IsOpen;
            Keyboard kb = Keyboard.current;
            if (blocked || kb == null) return;

            if (combat)
            {
                if (kb.spaceKey.wasPressedThisFrame && cm.IsPlayerTurn) cm.RequestEndTurn();
            }
            else if (kb.rKey.wasPressedThisFrame)
            {
                Rest();
            }
        }

        private void OnCorner()
        {
            CombatManager cm = CombatManager.Instance;
            if (cm != null && cm.InCombat)
            {
                if (cm.IsPlayerTurn) cm.RequestEndTurn();
                return;
            }
            Rest();
        }

        /// Odpoczynek: pełne HP i mana, nieprzytomni wstają. Nie w walce i nie przy wrogach.
        public void Rest()
        {
            if (CombatManager.Instance != null && CombatManager.Instance.InCombat)
            {
                Fx.Banner("Nie można odpoczywać w trakcie walki", new Color(1f, 0.5f, 0.4f, 1f));
                Sfx.Play(SfxId.Error);
                return;
            }

            PartyMember leader = Party.Leader;
            if (leader == null) return;

            bool enemyNear = FindObjectsByType<Unit>(FindObjectsSortMode.None).Any(u =>
                u.IsEnemy && u.Stats != null && u.Stats.IsAlive && u.Group != null && !u.Group.Resolved &&
                Mathf.Max(Mathf.Abs(u.CurrentCell.x - leader.CurrentCell.x), Mathf.Abs(u.CurrentCell.y - leader.CurrentCell.y)) <= 8);
            if (enemyNear)
            {
                Fx.Banner("Wrogowie są zbyt blisko, by odpocząć", new Color(1f, 0.5f, 0.4f, 1f));
                Sfx.Play(SfxId.Error);
                return;
            }

            foreach (Unit member in Party.Members())
            {
                member.Revive(member.Stats.MaxHp);
                member.Stats.Mana = member.Stats.MaxMana;
                Orbs.Refill(member.Stats);
                Fx.Popup(member.transform.position + Vector3.up, "Odpoczynek", new Color(0.6f, 1f, 0.6f, 1f), 0.8f);
            }
            Fx.Banner("Drużyna odpoczęła", new Color(0.6f, 1f, 0.6f, 1f));
            GameLog.Add("<color=#8fe08f>Drużyna odpoczywa: pełne HP, mana i kule.</color>");
            Sfx.Play(SfxId.Heal);
            Party.NotifyChanged();
        }
    }
}
