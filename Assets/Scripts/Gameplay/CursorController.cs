using UnityEngine;
using UnityEngine.EventSystems;
using RPG.Combat;
using RPG.Dialogue;
using RPG.Prototype;
using RPG.Rules;
using RPG.UI;

namespace RPG.Gameplay
{
    /// Kursor jak w BG3: biały kontur na postaci pod kursorem, jej nazwa i HP w banerze u góry ekranu,
    /// mała podpowiedź przy kursorze (co zrobi kliknięcie, w walce szansa ataku). W eksploracji podgląd ścieżki.
    [DefaultExecutionOrder(50)]
    public class CursorController : MonoBehaviour
    {
        private Vector2Int _lastCell = IsoWorld.None;
        private Vector2Int _lastLeaderCell = IsoWorld.None;
        private bool _drewHighlights;
        private HoverOutline _outlined;

        private void Update()
        {
            IsoWorld iso = IsoWorld.Instance;
            if (iso == null) return;

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool combat = CombatManager.Instance != null && CombatManager.Instance.InCombat;
            bool blocked = overUi || DialogueManager.IsOpen || PauseMenu.IsPaused || DiceRollOverlay.IsOpen;

            UpdateHover(blocked, combat);

            if (combat)
            {
                _lastCell = IsoWorld.None;
                _drewHighlights = false;
                return;
            }

            if (blocked)
            {
                ClearIfNeeded(iso);
                return;
            }

            PartyMember leader = Party.Leader;
            Vector2Int cell = iso.MouseCell();
            Vector2Int leaderCell = leader != null ? leader.CurrentCell : IsoWorld.None;
            if (cell == _lastCell && leaderCell == _lastLeaderCell) return;

            _lastCell = cell;
            _lastLeaderCell = leaderCell;
            iso.ClearHighlights();
            _drewHighlights = true;
            if (leader == null || !iso.Map.InBounds(cell)) return;

            WorldInteractable hovered = HoveredInteractable();
            if (hovered != null)
            {
                iso.SetHighlight(hovered.Cell, HighlightKind.Selected);
                return;
            }

            if (!iso.Map.IsWalkable(cell))
            {
                iso.SetHighlight(cell, HighlightKind.Attack);
                return;
            }

            foreach (Vector2Int step in iso.Map.FindPath(leader.CurrentCell, cell, Party.EnemyCells()))
            {
                iso.SetHighlight(step, HighlightKind.Path);
            }
            iso.SetHighlight(cell, HighlightKind.Hover);
        }

        private void OnDisable()
        {
            SetOutline(null);
            HoverBanner.Clear();
            TooltipPanel.Hide(this);
        }

        private void ClearIfNeeded(IsoWorld iso)
        {
            if (!_drewHighlights) return;
            iso.ClearHighlights();
            _drewHighlights = false;
            _lastCell = IsoWorld.None;
        }

        private static WorldInteractable HoveredInteractable()
        {
            foreach (Collider2D hit in Physics2D.OverlapPointAll(IsoWorld.MouseWorld()))
            {
                WorldInteractable wi = hit.GetComponentInParent<WorldInteractable>();
                if (wi != null && wi.enabled) return wi;
            }
            return null;
        }

        private static Unit HoveredUnit()
        {
            foreach (Collider2D hit in Physics2D.OverlapPointAll(IsoWorld.MouseWorld()))
            {
                Unit unit = hit.GetComponentInParent<Unit>();
                if (unit != null && unit.Stats != null) return unit;
            }
            return null;
        }

        private void SetOutline(HoverOutline outline)
        {
            if (outline == _outlined) return;
            if (_outlined != null) _outlined.SetVisible(false);
            _outlined = outline;
            if (_outlined != null) _outlined.SetVisible(true);
        }

        private void UpdateHover(bool blocked, bool combat)
        {
            Unit unit = blocked ? null : HoveredUnit();
            WorldInteractable wi = blocked ? null : HoveredInteractable();

            SetOutline(unit != null && unit.Stats.IsAlive ? unit.GetComponent<HoverOutline>() : null);

            if (unit != null)
            {
                UnitStats s = unit.Stats;
                bool talk = wi != null && wi.enabled && wi.GetComponent<Unit>() == unit;
                bool party = !unit.IsEnemy && !talk && unit is PartyMember;
                string title = talk ? wi.Title : s.Name;
                Color color = unit.IsEnemy ? UiColors.Enemy : party ? UiColors.Party : UiColors.Neutral;

                string subtitle;
                if (unit.IsEnemy) subtitle = $"Wróg   •   poziom {s.Level}   •   KP {s.Armor}";
                else if (party) subtitle = $"{s.ClassName}   •   poziom {s.Level}   •   KP {s.Armor}";
                else subtitle = string.IsNullOrEmpty(s.ClassName) ? "" : s.ClassName;

                bool showHp = unit.IsEnemy || party;
                HoverBanner.Set(title, subtitle, color, s.Hp, showHp ? s.MaxHp : 0);

                string hint = HintFor(unit, talk, combat);
                if (string.IsNullOrEmpty(hint)) TooltipPanel.Hide(this);
                else TooltipPanel.Show(this, null, hint, color);
                return;
            }

            if (wi != null)
            {
                string text = wi.HoverText ?? "";
                int newline = text.IndexOf('\n');
                string subtitle = newline >= 0 ? text.Substring(newline + 1) : "";
                HoverBanner.Set(wi.Title, subtitle, UiColors.Gold, 0, 0);
                TooltipPanel.Hide(this);
                return;
            }

            HoverBanner.Clear();
            TooltipPanel.Hide(this);
        }

        /// Podpowiedź przy kursorze: w walce szansa ataku aktywnej postaci, poza walką co zrobi kliknięcie.
        private static string HintFor(Unit unit, bool talk, bool combat)
        {
            UnitStats s = unit.Stats;
            if (!s.IsAlive) return "<color=#a09a8c>Nieprzytomny</color>";

            CombatManager cm = CombatManager.Instance;
            if (combat)
            {
                Unit active = cm.ActiveUnit;
                if (!unit.IsEnemy || active == null || active.IsEnemy || !cm.IsPlayerTurn) return null;

                int distance = Mathf.Max(Mathf.Abs(active.CurrentCell.x - unit.CurrentCell.x), Mathf.Abs(active.CurrentCell.y - unit.CurrentCell.y));
                Weapon weapon = active.Stats.WeaponFor(distance);
                return AttackHint(active, unit, weapon, distance);
            }

            if (talk) return "<color=#c8c8c8>Kliknij, aby porozmawiać</color>";
            if (unit is PartyMember member && !member.IsControlled) return "<color=#c8c8c8>Kliknij, aby sterować tą postacią</color>";
            if (unit.IsEnemy) return "<color=#ffb080>Kliknij, aby zaatakować</color>";
            return null;
        }

        private const string Green = "7fe07f";
        private const string Red = "ff6a5a";

        /// Premia do trafienia aktywnej postaci w tego wroga: suma (zielona = premia, czerwona = kara)
        /// i składniki, zakres możliwych wyników k20 po modyfikatorze, unik celu i zasięg.
        private static string AttackHint(Unit active, Unit target, Weapon weapon, int distance)
        {
            var parts = CombatManager.AttackParts(active, target, weapon, 0);
            int modifier = 0;
            foreach (var part in parts) modifier += part.Value;

            var sb = new System.Text.StringBuilder();
            string total = modifier >= 0 ? $"+{modifier}" : modifier.ToString();
            sb.Append($"<b>{weapon.Name}</b>   Trafienie <size=26><b><color=#{(modifier >= 0 ? Green : Red)}>{total}</color></b></size>\n");
            foreach (var part in parts)
            {
                if (part.Value == 0) continue;
                string value = part.Value > 0 ? $"+{part.Value}" : part.Value.ToString();
                sb.Append($"<color=#a09a8c>{part.Key}</color>  <color=#{(part.Value > 0 ? Green : Red)}>{value}</color>\n");
            }

            int low = Mathf.Clamp(1 + modifier, 1, 20);
            int high = Mathf.Clamp(20 + modifier, 1, 20);
            sb.Append($"<color=#a09a8c>Wynik na pasku: {low}-{high}   Unik celu {target.Stats.DodgePct}%</color>");
            if (distance > active.Stats.MaxAttackRange) sb.Append("\n<color=#ff8070>Poza zasięgiem</color>");
            return sb.ToString();
        }
    }
}
