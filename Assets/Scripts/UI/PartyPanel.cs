using System.Collections.Generic;
using UnityEngine;
using RPG.Combat;
using RPG.Gameplay;
using RPG.Prototype;

namespace RPG.UI
{
    /// Pionowa kolumna portretów drużyny przy lewej krawędzi ekranu (jak w BG3).
    public class PartyPanel : MonoBehaviour
    {
        [SerializeField] private RectTransform column;
        [SerializeField] private PortraitCard cardTemplate;

        private readonly List<PortraitCard> _cards = new List<PortraitCard>();

        private void Awake()
        {
            cardTemplate.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_cards.Count == 0)
            {
                Build();
                return;
            }

            CombatManager combat = CombatManager.Instance;
            Unit active = combat != null && combat.InCombat ? combat.ActiveUnit : null;
            Unit selected = Selection.Current;

            foreach (PortraitCard card in _cards)
            {
                if (card.Unit == null) continue;
                card.Refresh(card.Unit == selected, card.Unit == active);
            }
        }

        private void Build()
        {
            List<Unit> members = Party.Members();
            if (members.Count == 0) return;
            foreach (Unit member in members)
            {
                if (member.Stats == null) return; // poczekaj, aż wszyscy dostaną statystyki
            }

            foreach (Unit member in members)
            {
                PortraitCard card = Instantiate(cardTemplate, column);
                card.gameObject.name = "Portret_" + member.Stats.Name;
                card.gameObject.SetActive(true);
                card.Bind(member);
                card.Clicked = OnCardClicked;
                card.LevelUpClicked = OnLevelUpClicked;
                _cards.Add(card);
            }
        }

        /// Wykrzyknik awansu: wybiera postać i otwiera kartę postaci (plusy przy cechach i umiejętnościach).
        private static void OnLevelUpClicked(Unit unit)
        {
            if (unit == null) return;
            Selection.Select(unit);
            Sfx.Play(SfxId.Click, 0.4f);
            if (InventoryWindow.Instance != null) InventoryWindow.Instance.Open();
        }

        private static void OnCardClicked(Unit unit, int clicks)
        {
            if (unit == null) return;
            Selection.Select(unit);
            Sfx.Play(SfxId.Click, 0.4f);
            if (clicks >= 2 && InventoryWindow.Instance != null) InventoryWindow.Instance.Open();
        }
    }
}
