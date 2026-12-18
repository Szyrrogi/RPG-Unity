using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using RPG.Combat;
using RPG.Dialogue;
using RPG.Gameplay;

namespace RPG.Prototype
{
    /// Członek drużyny. Jeden jest sterowany (jak w BG): klik na ziemię = ruch, na obiekt = podejście i interakcja,
    /// na wroga = walka z jego grupą, na innego bohatera = przejęcie sterowania nim (kamera przechodzi na niego).
    /// Pozostali idą po śladzie sterowanej postaci, każdy na swoim miejscu w szyku.
    public class PartyMember : Unit
    {
        /// Kolejność w drużynie (0 = bohater startowy). Decyduje o portretach i miejscu w szyku.
        [SerializeField] private int order;
        [SerializeField] private int trailLength = 60;

        private static readonly List<PartyMember> All = new List<PartyMember>();
        private static PartyMember _controlled;

        private static readonly Vector2Int[] HomeOffsets =
        {
            new Vector2Int(-1, -1), new Vector2Int(-2, 0), new Vector2Int(0, -2), new Vector2Int(-2, -2)
        };

        private readonly List<Vector2Int> _trail = new List<Vector2Int>();
        private WorldInteractable _target;
        private Vector2Int _followCell = IsoWorld.None;

        public int Order => order;

        protected override RPG.Rules.UnitStats CarriedStats => RPG.Gameplay.PartyState.For(order);

        /// Ostatnio odwiedzone komórki sterowanej postaci; reszta drużyny idzie po tym śladzie.
        public IReadOnlyList<Vector2Int> Trail => _trail;

        /// Sterowana postać (domyślnie ta z najniższą kolejnością).
        public static PartyMember Controlled
        {
            get
            {
                if (_controlled == null)
                {
                    _controlled = All.Where(m => m != null).OrderBy(m => m.order).FirstOrDefault();
                }
                return _controlled;
            }
        }

        public bool IsControlled => Controlled == this;

        /// Przejmuje sterowanie postacią: poprzednia staje i dołącza do szyku, kamera przechodzi na nową.
        public static bool TakeControl(PartyMember member)
        {
            if (member == null || member == Controlled) return false;
            if (member.Stats != null && !member.Stats.IsAlive) return false;

            PartyMember previous = Controlled;
            if (previous != null)
            {
                previous._target = null;
                previous.CancelRoute();
                previous._followCell = IsoWorld.None;
            }

            _controlled = member;
            member._target = null;
            member.CancelRoute();
            member._trail.Clear();
            member._trail.Add(member.CurrentCell);

            foreach (PartyMember m in All)
            {
                if (m != null) m._followCell = IsoWorld.None;
            }

            if (IsometricCamera.Instance != null) IsometricCamera.Instance.SetTarget(member.transform);
            return true;
        }

        private void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        private void OnDestroy()
        {
            All.Remove(this);
            if (_controlled == this) _controlled = null;
        }

        protected override void Start()
        {
            base.Start();
            RPG.Gameplay.PartyState.Remember(order, Stats);
            _trail.Add(CurrentCell);
        }

        private void Update()
        {
            if (IsoWorld.Instance == null || Stats == null) return;

            if (IsControlled) UpdateControlled();
            else UpdateFollower();

            Walk();
        }

        protected override void OnCellReached(Vector2Int cell)
        {
            if (!IsControlled) return;
            if (_trail.Count == 0 || _trail[_trail.Count - 1] != cell)
            {
                _trail.Add(cell);
                if (_trail.Count > trailLength) _trail.RemoveAt(0);
            }
        }

        // ------------------------------------------------------------------ sterowana postać

        private void UpdateControlled()
        {
            bool blocked = DialogueManager.IsOpen || PauseMenu.IsPaused;
            if (blocked)
            {
                Path.Clear();
                _target = null;
                return;
            }

            HandleClick();
            CheckInteraction();
        }

        private void HandleClick()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            IsoWorld world = IsoWorld.Instance;
            Vector3 point = IsoWorld.MouseWorld();
            Collider2D[] hits = Physics2D.OverlapPointAll(point);

            // Klik na innego bohatera: sterujemy nim
            foreach (Collider2D hit in hits)
            {
                PartyMember member = hit.GetComponentInParent<PartyMember>();
                if (member != null && member != this && member.Stats != null && member.Stats.IsAlive)
                {
                    Selection.Select(member);
                    Sfx.Play(SfxId.Click, 0.4f);
                    return;
                }
            }

            foreach (Collider2D hit in hits)
            {
                WorldInteractable interactable = hit.GetComponentInParent<WorldInteractable>();
                if (interactable != null && interactable.enabled)
                {
                    _target = interactable;
                    Approach(interactable);
                    Sfx.Play(SfxId.Click, 0.4f);
                    return;
                }
            }

            foreach (Collider2D hit in hits)
            {
                Unit unit = hit.GetComponentInParent<Unit>();
                if (unit != null && unit.IsEnemy && unit.Stats != null && unit.Stats.IsAlive && unit.Group != null && CombatManager.Instance != null)
                {
                    CombatManager.Instance.StartEncounter(unit.Group);
                    return;
                }
            }

            _target = null;
            Vector2Int cell = world.WorldToCell(point);
            if (!world.Map.InBounds(cell)) return;
            MoveTo(cell, true);
        }

        private void MoveTo(Vector2Int goal, bool showMarker)
        {
            IsoWorld world = IsoWorld.Instance;
            if (!world.Map.IsWalkable(goal)) goal = world.Map.NearestWalkable(goal, 3);

            RouteTo(goal, Party.EnemyCells());
            bool reachable = Path.Count > 0 || goal == CurrentCell;

            if (showMarker)
            {
                Fx.Marker(world.CellToWorld(goal), reachable ? new Color(1f, 0.9f, 0.4f, 1f) : new Color(1f, 0.3f, 0.3f, 1f));
                Sfx.Play(reachable ? SfxId.Click : SfxId.Error, 0.4f);
            }
        }

        /// Podchodzi do obiektu na jego zasięg: wybiera najbliższe osiągalne pole wokół niego
        /// (np. przed ladą, gdy karczmarz stoi za nią). Gdy żadne nie pasuje, idzie jak dawniej w jego stronę.
        private void Approach(WorldInteractable target)
        {
            IsoWorld world = IsoWorld.Instance;
            Vector2Int center = target.Cell;
            int range = target.InteractRange;
            Vector2Int here = CurrentCell;

            if (Mathf.Max(Mathf.Abs(here.x - center.x), Mathf.Abs(here.y - center.y)) <= range)
            {
                Path.Clear();
                return;
            }

            var candidates = new List<Vector2Int>();
            for (int dx = -range; dx <= range; dx++)
            {
                for (int dy = -range; dy <= range; dy++)
                {
                    var cell = new Vector2Int(center.x + dx, center.y + dy);
                    if (cell != center && world.Map.IsWalkable(cell)) candidates.Add(cell);
                }
            }
            candidates.Sort((a, b) => (a - here).sqrMagnitude.CompareTo((b - here).sqrMagnitude));

            ISet<Vector2Int> enemies = Party.EnemyCells();
            for (int i = 0; i < candidates.Count && i < 6; i++)
            {
                RouteTo(candidates[i], enemies);
                if (Path.Count > 0) return;
            }

            MoveTo(center, false);
        }

        private void CheckInteraction()
        {
            if (_target == null) return;

            Vector2Int targetCell = _target.Cell;
            int distance = Mathf.Max(Mathf.Abs(CurrentCell.x - targetCell.x), Mathf.Abs(CurrentCell.y - targetCell.y));

            if (distance <= _target.InteractRange && !IsStepping)
            {
                Path.Clear();
                WorldInteractable target = _target;
                _target = null;
                target.Interact(this);
            }
            else if (!IsStepping && Path.Count == 0)
            {
                _target = null; // brak drogi
            }
        }

        // ------------------------------------------------------------------ pozostali członkowie

        private void UpdateFollower()
        {
            PartyMember leader = Controlled;
            if (leader == null || PauseMenu.IsPaused || !Stats.IsAlive || IsStepping) return;

            Vector2Int desired = PickTarget(leader);
            if (desired == CurrentCell)
            {
                _followCell = desired;
                Path.Clear();
                return;
            }

            if (desired != _followCell || Path.Count == 0)
            {
                _followCell = desired;
                RouteTo(desired);
            }
        }

        /// Miejsce w szyku: kolejni członkowie (wg kolejności) bez sterowanej postaci.
        private int FormationSlot(PartyMember leader)
        {
            int slot = 0;
            foreach (PartyMember m in All.Where(m => m != null && m != leader).OrderBy(m => m.order))
            {
                if (m == this) return slot;
                slot++;
            }
            return slot;
        }

        /// Cel: komórka śladu sterowanej postaci, `2 * (miejsce + 1)` kroków za nią. Gdy ślad jest za krótki,
        /// członek idzie na swoje miejsce obok niej.
        private Vector2Int PickTarget(PartyMember leader)
        {
            int slot = FormationSlot(leader);
            IReadOnlyList<Vector2Int> trail = leader.Trail;
            int index = trail.Count - 1 - 2 * (slot + 1);
            if (index >= 0) return trail[index];

            Vector2Int offset = HomeOffsets[slot % HomeOffsets.Length];
            return IsoWorld.Instance.Map.NearestWalkable(leader.CurrentCell + offset, 2);
        }
    }
}
