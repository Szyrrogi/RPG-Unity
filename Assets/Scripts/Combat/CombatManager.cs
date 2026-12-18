using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using RPG.Dialogue;
using RPG.Gameplay;
using RPG.Prototype;
using RPG.Rules;
using RPG.UI;

namespace RPG.Combat
{
    /// Walka turowa wg dokumentu zasad:
    /// pasek inicjatywy (20 + Inicjatywa na tik, tura od 100, nadwyżka zostaje), 3 akcje na turę, +1 many na turę,
    /// atak: unik, k20 + opanowanie + cecha − KP − zmęczenie → przedział obrażeń broni, kryt podwaja kości.
    /// Akcje wybiera się w hotbarze (Hotbar wywołuje Request...). Bez trybu: klik na pole w zasięgu = ruch,
    /// klik na wroga w zasięgu broni = atak. PPM albo Esc anuluje tryb.
    public class CombatManager : MonoBehaviour
    {
        public const int ActionsPerTurn = 3;
        private const int TurnThreshold = 100;

        private static readonly Vector2Int[] Directions =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        private static readonly Color DamageColor = new Color(1f, 0.35f, 0.3f, 1f);
        private static readonly Color CritColor = new Color(1f, 0.85f, 0.2f, 1f);
        private static readonly Color HealColor = new Color(0.45f, 1f, 0.5f, 1f);
        private static readonly Color MissColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        private static readonly Color MagicColor = new Color(0.75f, 0.45f, 1f, 1f);

        public static CombatManager Instance { get; private set; }
        public bool InCombat { get; private set; }

        private enum Phase { None, PlayerTurn, EnemyTurn, Busy, Finished }
        private enum Mode { None, Move, Attack, Ability }

        private readonly List<Unit> _units = new List<Unit>();
        private Unit _active;
        private Phase _phase = Phase.None;
        private Mode _mode = Mode.None;
        private Ability _ability;
        private float _aiTimer;
        private CombatUi _ui;
        private EncounterGroup _group;
        private int _xpPool;
        private Loot _loot = new Loot();
        private bool _victory;

        // ------------------------------------------------------------------ stan dla interfejsu

        /// Postać, która ma teraz turę (null poza walką).
        public Unit ActiveUnit => InCombat ? _active : null;
        public bool IsPlayerTurn => InCombat && _phase == Phase.PlayerTurn && _active != null && !_active.IsEnemy;
        public bool IsMoveMode => _mode == Mode.Move;
        public bool IsAttackMode => _mode == Mode.Attack;
        public Ability PendingAbility => _mode == Mode.Ability ? _ability : null;

        public bool CanUse(Ability a) => _active != null && a != null && !a.IsPassive && _active.ActionsLeft >= a.ActionCost && _active.Stats.Mana >= ManaCostFor(_active, a);

        /// Koszt many po Skupieniu (połowa, w górę).
        public static int ManaCostFor(Unit caster, Ability a) => a.IsSpell && caster != null && caster.FocusReady ? (a.ManaCost + 1) / 2 : a.ManaCost;

        private void Awake()
        {
            Instance = this;
            _ui = FindFirstObjectByType<CombatUi>();
            if (_ui != null) _ui.OnFinish = Finish;
            DialogueManager.CombatRequested += OnCombatRequested;
        }

        private void OnDestroy()
        {
            DialogueManager.CombatRequested -= OnCombatRequested;
        }

        private void OnCombatRequested(string groupId)
        {
            EncounterGroup group = EncounterGroup.Find(groupId);
            if (group != null) StartEncounter(group);
        }

        private void Update()
        {
            if (!InCombat) return;

            foreach (Unit unit in _units)
            {
                if (unit != null) unit.Walk();
            }

            if (PauseMenu.IsPaused) return;

            HandleCancel();
            if (_phase == Phase.PlayerTurn) HandlePlayerClick();
            else if (_phase == Phase.EnemyTurn) RunEnemyAi();

            RefreshHighlights();
        }

        // ------------------------------------------------------------------ polecenia z hotbara

        public void RequestMove() => SetMode(_mode == Mode.Move ? Mode.None : Mode.Move);

        public void RequestAttack() => SetMode(_mode == Mode.Attack ? Mode.None : Mode.Attack);

        public void RequestAbility(Ability ability)
        {
            if (!IsPlayerTurn || ability == null) return;
            if (ability.Effect == AbilityEffect.OrbWeave || ability.Effect == AbilityEffect.OrbReshuffle)
            {
                if (OrbPanel.Instance != null) OrbPanel.Instance.Open(_active, ability.Effect == AbilityEffect.OrbReshuffle);
                return;
            }
            if (_orbCast) DropOrbCast();
            if (_mode == Mode.Ability && _ability == ability)
            {
                SetMode(Mode.None);
                return;
            }
            if (!CanUse(ability))
            {
                Sfx.Play(SfxId.Error, 0.4f);
                GameLog.Add(ability.IsPassive ? $"{ability.Name} działa samo." : _active.Stats.Mana < ManaCostFor(_active, ability) ? "Za mało many." : "Za mało akcji.");
                return;
            }
            if (ability.Target == AbilityTarget.Self)
            {
                StartCoroutine(AbilityRoutine(_active, _active, ability));
                return;
            }
            _ability = ability;
            SetMode(Mode.Ability);
        }

        // ------------------------------------------------------------------ kule zaklinacza

        /// Czar z kul czeka na wybór celu (kule już zużyte; anulowanie = kule przepadają).
        private bool _orbCast;

        /// Ułożenie 3 kul: zużywa kule, sprawdza znane zaklęcia, losuje z pasujących albo splot wybucha.
        public bool RequestOrbCast(OrbColor[] sequence)
        {
            if (!IsPlayerTurn || _active == null || !_active.Stats.UsesOrbs || sequence == null || sequence.Length != Orbs.SequenceLength) return false;
            UnitStats s = _active.Stats;
            if (_active.ActionsLeft < Orbs.CastActions)
            {
                Sfx.Play(SfxId.Error, 0.4f);
                GameLog.Add($"Splatanie kul wymaga {Orbs.CastActions} akcji.");
                return false;
            }
            var need = new int[Orbs.Count];
            foreach (OrbColor c in sequence) need[(int)c]++;
            for (int i = 0; i < Orbs.Count; i++)
            {
                if (need[i] > s.Orbs[i])
                {
                    Sfx.Play(SfxId.Error, 0.4f);
                    GameLog.Add($"Za mało kul ({Orbs.Names[i]}).");
                    return false;
                }
            }
            if (_orbCast) DropOrbCast();
            for (int i = 0; i < Orbs.Count; i++) s.Orbs[i] -= need[i];

            List<OrbSpell> matches = Orbs.Matching(s, sequence);
            string seq = Orbs.Describe(sequence);
            if (matches.Count == 0)
            {
                GameLog.Add($"{s.Name} splata kule {seq}... <color=#ff9080>nic nie pasuje, splot pęka!</color>");
                StartCoroutine(OrbFizzleRoutine(_active));
                return true;
            }

            OrbSpell spell = matches[Random.Range(0, matches.Count)];
            if (matches.Count > 1)
                GameLog.Add($"{s.Name} splata kule {seq}: pasuje {string.Join(", ", matches.Select(m => m.Name))}. Wychodzi <b>{spell.Name}</b>!");
            else
                GameLog.Add($"{s.Name} splata kule {seq}: <b>{spell.Name}</b>.");

            Ability a = spell.MakeAbility();
            a.ActionCost = Orbs.CastActions;
            a.ManaCost = 0;
            Sfx.Play(SfxId.Magic, 0.5f);
            Fx.Popup(_active.transform.position + Vector3.up * 1.3f, spell.Name, MagicColor, 1.1f);
            Party.NotifyChanged();

            _ability = a;
            _mode = Mode.Ability;
            _orbCast = true;
            _ui.SetMode($"{a.Name}: wybierz cel (anulowanie = kule przepadają)");
            return true;
        }

        /// Przetasowanie: 2 kule jednego koloru → 1 kula innego koloru (1 akcja).
        public bool RequestReshuffle(OrbColor from, OrbColor to)
        {
            if (!IsPlayerTurn || _active == null || !_active.Stats.UsesOrbs || from == to) return false;
            UnitStats s = _active.Stats;
            if (_active.ActionsLeft < Orbs.ReshuffleActions || s.Orbs[(int)from] < 2)
            {
                Sfx.Play(SfxId.Error, 0.4f);
                GameLog.Add(s.Orbs[(int)from] < 2 ? $"Za mało kul ({Orbs.Names[(int)from]})." : "Za mało akcji.");
                return false;
            }
            if (_orbCast) DropOrbCast();
            s.Orbs[(int)from] -= 2;
            s.Orbs[(int)to] += 1;
            _active.ActionsLeft -= Orbs.ReshuffleActions;
            Sfx.Play(SfxId.Magic, 0.4f);
            Fx.Popup(_active.transform.position + Vector3.up * 1.2f, "Przetasowanie", MagicColor, 0.9f);
            GameLog.Add($"{s.Name} przetasowuje kule: 2× {Orbs.Names[(int)from]} → 1× {Orbs.Names[(int)to]}.");
            Party.NotifyChanged();
            AfterAction();
            return true;
        }

        private void DropOrbCast()
        {
            if (!_orbCast) return;
            _orbCast = false;
            GameLog.Add("<color=#ff9080>Splot się rozpadł, kule przepadły.</color>");
        }

        /// Nic nie pasuje: kule przepadają, a czar wybucha słabym efektem w losowy cel w pobliżu.
        private IEnumerator OrbFizzleRoutine(Unit caster)
        {
            _phase = Phase.Busy;
            _mode = Mode.None;
            _ui.SetMode("");

            var nearby = _units.Where(u => u != caster && u.Stats.IsAlive && Distance(u, caster) <= 3).ToList();
            Unit target = nearby.Count > 0 ? nearby[Random.Range(0, nearby.Count)] : caster;
            string type = Orbs.RandomTypes[Random.Range(0, Orbs.RandomTypes.Length)];
            int damage = Dice.RollDice(1, 6);

            Sfx.Play(SfxId.Thunder, 0.5f);
            if (caster.Visuals != null) caster.Visuals.Flash(new Color(1f, 0.4f, 0.9f, 1f), 1f);
            Fx.Popup(caster.transform.position + Vector3.up * 1.3f, "Splot pęka!", new Color(1f, 0.5f, 0.8f, 1f), 1.1f);
            yield return Fx.Projectile(caster.transform.position + Vector3.up * 0.5f, target.transform.position + Vector3.up * 0.4f, new Color(1f, 0.5f, 0.9f, 1f), 0.3f);
            GameLog.Add($"Wybuch splotu trafia {target.Stats.Name}: <color=#d0a0ff>{damage} obr. ({type})</color>");
            ApplyDamage(target, damage, false, MagicColor);

            yield return new WaitForSeconds(0.5f);
            caster.ActionsLeft -= Orbs.CastActions;
            Party.NotifyChanged();
            AfterAction();
        }

        /// Mikstura z plecaka aktywnej postaci (1 akcja).
        public void RequestItem(string itemId)
        {
            if (!IsPlayerTurn || _active.ActionsLeft < 1) return;
            ItemStack stack = _active.Stats.Backpack.FirstOrDefault(s => s.Def.Id == itemId);
            string result = Inventory.Use(_active.Stats, stack);
            if (result == null)
            {
                Sfx.Play(SfxId.Error, 0.4f);
                return;
            }

            Fx.Popup(_active.transform.position + Vector3.up, result, HealColor, 1.1f);
            if (_active.Visuals != null) _active.Visuals.Flash(HealColor, 0.8f);
            _active.PlayTrigger("Item");
            Sfx.Play(SfxId.Heal);
            GameLog.Add($"{_active.Stats.Name} używa: {stack.Def.Name} ({result})");
            _active.ActionsLeft--;
            Party.NotifyChanged();
            AfterAction();
        }

        public void RequestEndTurn()
        {
            if (IsPlayerTurn) EndTurn();
        }

        // ------------------------------------------------------------------ start i tury

        public void StartEncounter(EncounterGroup group)
        {
            if (InCombat || group == null || group.Resolved) return;

            List<Unit> enemies = group.AliveMembers();
            List<Unit> party = Party.Members().Where(m => m.Stats.IsAlive).ToList();
            if (enemies.Count == 0 || party.Count == 0) return;

            if (DialogueManager.IsOpen) DialogueManager.Instance.Close();
            if (LootWindow.Instance != null) LootWindow.Instance.Close();
            if (InventoryWindow.Instance != null) InventoryWindow.Instance.Close();

            InCombat = true;
            _group = group;
            _xpPool = 0;
            _loot = new Loot();
            _victory = false;
            _units.Clear();
            _units.AddRange(party);
            _units.AddRange(enemies);

            foreach (Unit unit in _units)
            {
                unit.CancelRoute();
                if (!unit.IsEnemy) unit.enabled = false;
                unit.Progress = 0;
                unit.ActionsLeft = 0;
                unit.ResetCombatEffects();
            }

            IsoWorld.Instance.ClearHighlights();
            _ui.Show(true);
            GameLog.Add($"<color=#ff9080><b>Walka: {group.DisplayName}!</b></color>");
            Fx.Banner("Walka!", new Color(1f, 0.45f, 0.35f, 1f), 1.2f);
            Sfx.Play(SfxId.Crit, 0.4f);
            AdvanceTurn();
        }

        private void AdvanceTurn()
        {
            if (CheckEnd()) return;

            _active = NextActor();
            _active.ActionsLeft = ActionsPerTurn;
            _active.AttacksThisTurn = 0;
            _active.RiposteUsed = false;
            if (_active.RegenTurns > 0 && _active.Stats.IsAlive)
            {
                int before = _active.Stats.Hp;
                _active.Stats.Hp = Mathf.Min(_active.Stats.MaxHp, _active.Stats.Hp + _active.RegenAmount);
                int healed = _active.Stats.Hp - before;
                _active.RegenTurns--;
                if (healed > 0)
                {
                    Fx.Popup(_active.transform.position + Vector3.up, $"+{healed}", HealColor, 1f);
                    GameLog.Add($"{_active.Stats.Name}: regeneracja <color=#8fe08f>+{healed} HP</color>");
                }
            }
            if (_active.Stats.MaxMana > 0) _active.Stats.Mana = Mathf.Min(_active.Stats.MaxMana, _active.Stats.Mana + 1);

            _mode = Mode.None;
            _ability = null;
            _ui.SetMode("");
            FocusCamera(_active.transform);
            if (!_active.IsEnemy) Selection.Select(_active);

            _phase = _active.IsEnemy ? Phase.EnemyTurn : Phase.PlayerTurn;
            _aiTimer = 0.8f;
            RefreshUi();

            if (_active.IsEnemy) Fx.Banner($"Tura wroga: {_active.Stats.Name}", new Color(1f, 0.55f, 0.45f, 1f), 1f);
            else Fx.Banner($"Twoja tura: {_active.Stats.Name}", new Color(0.6f, 0.85f, 1f, 1f), 1f);
            Sfx.Play(SfxId.Turn, 0.4f);
            GameLog.Add(_active.IsEnemy ? $"<color=#ff9080>Tura: {_active.Stats.Name}</color>" : $"<color=#9fc4ff>Tura: {_active.Stats.Name}</color>");
        }

        private void EndTurn()
        {
            DropOrbCast();
            if (_active != null)
            {
                _active.Progress -= TurnThreshold; // nadwyżka zostaje na pasku
                _active.TickEffects();
            }
            _active = null;
            _mode = Mode.None;
            _ability = null;
            _ui.SetMode("");
            AdvanceTurn();
        }

        /// Po akcji: koniec walki, koniec tury albo kolejna akcja.
        private void AfterAction()
        {
            _mode = Mode.None;
            _ability = null;
            _ui.SetMode("");
            if (CheckEnd()) return;

            if (_active == null || !_active.Stats.IsAlive || _active.ActionsLeft <= 0)
            {
                EndTurn();
                return;
            }

            _phase = _active.IsEnemy ? Phase.EnemyTurn : Phase.PlayerTurn;
            _aiTimer = 0.35f;
            RefreshUi();
        }

        private void RefreshUi()
        {
            if (_active == null) return;
            _ui.RefreshQueue(BuildQueue(9), _active);
        }

        /// Pierwsza jednostka z paskiem >= 100. Gdy nikt nie przekroczy progu, wszyscy dostają tik (20 + Inicjatywa).
        private Unit NextActor()
        {
            var alive = _units.Where(u => u.Stats.IsAlive).ToList();
            while (true)
            {
                Unit best = null;
                foreach (Unit u in alive)
                {
                    if (u.Progress >= TurnThreshold && (best == null || Outranks(u.Progress, u, best.Progress, best))) best = u;
                }
                if (best != null) return best;

                foreach (Unit u in alive) u.Progress += 20 + u.Stats.Initiative;
            }
        }

        private static bool Outranks(int progressA, Unit a, int progressB, Unit b)
        {
            if (progressA != progressB) return progressA > progressB;
            if (a.Stats.Initiative != b.Stats.Initiative) return a.Stats.Initiative > b.Stats.Initiative;
            return !a.IsEnemy && b.IsEnemy; // remis: gracze przed wrogami
        }

        /// Podgląd kolejki na kolejne tury (symulacja na kopii pasków).
        private List<Unit> BuildQueue(int count)
        {
            var result = new List<Unit>();
            if (_active != null) result.Add(_active);

            var progress = new Dictionary<Unit, int>();
            foreach (Unit u in _units)
            {
                if (u.Stats.IsAlive) progress[u] = u.Progress;
            }
            if (_active != null && progress.ContainsKey(_active)) progress[_active] -= TurnThreshold;

            while (result.Count < count && progress.Count > 0)
            {
                Unit best = null;
                foreach (var entry in progress)
                {
                    if (entry.Value < TurnThreshold) continue;
                    if (best == null || Outranks(entry.Value, entry.Key, progress[best], best)) best = entry.Key;
                }

                if (best != null)
                {
                    result.Add(best);
                    progress[best] -= TurnThreshold;
                    continue;
                }

                foreach (Unit u in progress.Keys.ToList()) progress[u] += 20 + u.Stats.Initiative;
            }
            return result;
        }

        // ------------------------------------------------------------------ gracz

        /// Esc albo prawy przycisk myszy anulują wybrany tryb (jak w BG3).
        private void HandleCancel()
        {
            if (_mode == Mode.None) return;
            bool rightClick = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
            if (rightClick || UiInput.TakeEscape()) SetMode(Mode.None);
        }

        private void SetMode(Mode mode)
        {
            if (_phase != Phase.PlayerTurn && mode != Mode.None) return;
            if (_orbCast && mode != Mode.Ability) DropOrbCast();
            _mode = mode;
            if (mode != Mode.Ability) _ability = null;

            string text = mode == Mode.Move ? "Ruch: wybierz pole"
                : mode == Mode.Attack ? "Atak: wybierz wroga"
                : mode == Mode.Ability && _ability != null ? $"{_ability.Name}: wybierz cel"
                : "";
            _ui.SetMode(text);
            if (mode != Mode.None) Sfx.Play(SfxId.Click, 0.35f);
        }

        private void HandlePlayerClick()
        {
            if (_active == null || _active.IsEnemy) return;
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (_active.ActionsLeft <= 0) return;

            Unit clicked = UnitAtCursor();

            switch (_mode)
            {
                case Mode.Ability:
                    TryAbility(clicked);
                    return;
                case Mode.Attack:
                    TryAttack(clicked, true);
                    return;
                case Mode.Move:
                    TryMove(true);
                    return;
            }

            // Bez trybu: wróg = atak, pole = ruch
            if (clicked != null && clicked.IsEnemy && clicked.Stats.IsAlive) TryAttack(clicked, true);
            else TryMove(false);
        }

        private void TryMove(bool reportErrors)
        {
            IsoWorld iso = IsoWorld.Instance;
            Vector2Int goal = iso.MouseCell();
            if (!iso.Map.InBounds(goal) || goal == _active.CurrentCell) return;

            List<Vector2Int> path = iso.Map.FindPath(_active.CurrentCell, goal, OccupiedCellsExcept(_active));
            if (path.Count == 0 || path.Count > _active.CombatMoveRange)
            {
                if (reportErrors) GameLog.Add(path.Count == 0 ? "Tam nie da się dojść." : $"Za daleko (zasięg {_active.CombatMoveRange} pól).");
                Sfx.Play(SfxId.Error, 0.35f);
                return;
            }

            Fx.Marker(iso.CellToWorld(goal), new Color(1f, 0.9f, 0.4f, 1f));
            StartCoroutine(MoveRoutine(_active, path));
        }

        private void TryAttack(Unit target, bool reportErrors)
        {
            if (target == null || !target.IsEnemy || !target.Stats.IsAlive) return;

            int range = _active.Stats.MaxAttackRange;
            if (Distance(_active, target) > range)
            {
                if (reportErrors) GameLog.Add(range > 1 ? $"Cel poza zasięgiem ({range} pól)." : "Cel poza zasięgiem (sąsiednie pole).");
                Sfx.Play(SfxId.Error, 0.35f);
                return;
            }

            StartCoroutine(AttackRoutine(_active, target, 0, 1));
        }

        private void TryAbility(Unit target)
        {
            Ability a = _ability;
            if (a == null || target == null || !target.Stats.IsAlive) return;

            bool validTarget = a.Target == AbilityTarget.Enemy ? target.IsEnemy : !target.IsEnemy;
            int range = AbilityRange(_active, a);
            if (!validTarget || Distance(_active, target) > range)
            {
                GameLog.Add(validTarget ? "Cel poza zasięgiem." : "Nieprawidłowy cel.");
                Sfx.Play(SfxId.Error, 0.35f);
                return;
            }

            _orbCast = false;
            StartCoroutine(AbilityRoutine(_active, target, a));
        }

        /// Potężny cios używa broni wręcz; pozostałe zdolności mają własny zasięg.
        private static int AbilityRange(Unit caster, Ability a) => a.Effect == AbilityEffect.PowerAttack ? caster.Stats.Weapon.Range : a.Range;

        // ------------------------------------------------------------------ akcje (korutyny)

        private IEnumerator MoveRoutine(Unit unit, List<Vector2Int> path)
        {
            _phase = Phase.Busy;
            _mode = Mode.None;
            _ui.SetMode("");
            unit.SetRoute(path);
            while (!unit.IsIdle) yield return null;

            unit.ActionsLeft--;
            AfterAction();
        }

        private IEnumerator AttackRoutine(Unit attacker, Unit target, int rollBonus, int actionCost)
        {
            _phase = Phase.Busy;
            _mode = Mode.None;
            _ui.SetMode("");

            int distance = Distance(attacker, target);
            Weapon weapon = attacker.Stats.WeaponFor(distance);
            bool ranged = weapon.Range > 1 && distance > 1;

            // Najpierw rzut (ładowanie paska 1-20), potem cios
            HitResult hit = RollHit(attacker, target, weapon, rollBonus);
            if (!hit.Dodged) yield return RollBar(attacker, target, hit);

            attacker.PlayTrigger("Slash");
            if (ranged)
            {
                yield return Fx.Projectile(attacker.transform.position + Vector3.up * 0.4f, target.transform.position + Vector3.up * 0.4f, new Color(1f, 0.9f, 0.6f, 1f), 0.25f);
                ApplyHit(attacker, target, hit);
            }
            else if (attacker.Visuals != null)
            {
                yield return attacker.Visuals.Lunge(target.transform.position, () => ApplyHit(attacker, target, hit));
            }
            else
            {
                ApplyHit(attacker, target, hit);
            }
            attacker.HasAttacked = true;

            if (hit.Dodged && !ranged && CanRiposte(target, attacker)) yield return RiposteRoutine(target, attacker);

            yield return new WaitForSeconds(0.45f);
            attacker.ActionsLeft -= actionCost;
            attacker.AttacksThisTurn++;
            AfterAction();
        }

        private IEnumerator AbilityRoutine(Unit caster, Unit target, Ability ability)
        {
            _phase = Phase.Busy;
            _mode = Mode.None;
            _ui.SetMode("");
            caster.Stats.Mana -= ManaCostFor(caster, ability);
            if (ability.IsSpell && caster.FocusReady && ability.ManaCost > 0) caster.FocusReady = false;

            switch (ability.Effect)
            {
                case AbilityEffect.MagicDamage:
                {
                    caster.PlayTrigger("Slash");
                    Sfx.Play(SfxId.Magic);
                    yield return Fx.Projectile(caster.transform.position + Vector3.up * 0.5f, target.transform.position + Vector3.up * 0.4f, MagicColor, 0.35f);
                    int damage = SpellPower(caster, Dice.RollDice(ability.DiceCount, ability.DiceSides) + ability.Bonus);
                    string bonus = ability.Bonus > 0 ? $"+{ability.Bonus}" : "";
                    string type = ability.RandomDamageType ? Orbs.RandomTypes[Random.Range(0, Orbs.RandomTypes.Length)] : ability.DamageType;
                    GameLog.Add($"{caster.Stats.Name} → {target.Stats.Name}: {ability.Name} ({ability.DiceCount}k{ability.DiceSides}{bonus}) = <color=#d0a0ff>{damage} obr. ({type})</color>");
                    ApplyDamage(target, damage, false, MagicColor);
                    if (target.Stats.IsAlive && ability.SlowTurns > 0)
                    {
                        target.SlowTurns = Mathf.Max(target.SlowTurns, ability.SlowTurns);
                        Fx.Popup(target.transform.position + Vector3.up * 1.5f, "Spowolniony", new Color(0.6f, 0.8f, 1f, 1f), 0.9f);
                    }
                    if (target.Stats.IsAlive && ability.RootTurns > 0)
                    {
                        target.RootTurns = Mathf.Max(target.RootTurns, ability.RootTurns);
                        Fx.Popup(target.transform.position + Vector3.up * 1.5f, "Unieruchomiony", new Color(0.55f, 0.85f, 0.45f, 1f), 0.9f);
                    }
                    break;
                }
                case AbilityEffect.Heal:
                {
                    caster.PlayTrigger("Item");
                    Sfx.Play(SfxId.Heal);
                    yield return new WaitForSeconds(0.2f);
                    int heal = SpellPower(caster, Dice.RollDice(ability.DiceCount, ability.DiceSides) + ability.Bonus);
                    int before = target.Stats.Hp;
                    target.Stats.Hp = Mathf.Min(target.Stats.MaxHp, target.Stats.Hp + heal);
                    int healed = target.Stats.Hp - before;
                    Fx.Popup(target.transform.position + Vector3.up, $"+{healed}", HealColor, 1.3f);
                    if (target.Visuals != null) target.Visuals.Flash(HealColor, 1f);
                    GameLog.Add($"{caster.Stats.Name} leczy {target.Stats.Name}: <color=#8fe08f>+{healed} HP</color>");
                    if (ability.RegenTurns > 0)
                    {
                        target.RegenTurns = ability.RegenTurns;
                        target.RegenAmount = ability.RegenPerTurn;
                        GameLog.Add($"{target.Stats.Name} regeneruje się: +{ability.RegenPerTurn} HP przez {ability.RegenTurns} tury.");
                    }
                    break;
                }
                case AbilityEffect.PowerAttack:
                {
                    Fx.Popup(caster.transform.position + Vector3.up * 1.2f, ability.Name + "!", CritColor, 0.9f);
                    Weapon weapon = caster.Stats.Weapon;
                    HitResult hit = RollHit(caster, target, weapon, ability.RollBonus);
                    if (!hit.Dodged) yield return RollBar(caster, target, hit);

                    caster.PlayTrigger("Slash");
                    if (caster.Visuals != null)
                    {
                        yield return caster.Visuals.Lunge(target.transform.position, () => ApplyHit(caster, target, hit), 0.5f, 0.13f);
                    }
                    else
                    {
                        ApplyHit(caster, target, hit);
                    }
                    caster.AttacksThisTurn++;
                    caster.HasAttacked = true;
                    if (hit.Dodged && CanRiposte(target, caster)) yield return RiposteRoutine(target, caster);
                    break;
                }
                case AbilityEffect.AreaDamage:
                case AbilityEffect.AreaSlow:
                {
                    caster.PlayTrigger("Slash");
                    Sfx.Play(SfxId.Magic);
                    yield return Fx.Projectile(caster.transform.position + Vector3.up * 0.5f, target.transform.position + Vector3.up * 0.4f, MagicColor, 0.35f);
                    Vector2Int center = target.CurrentCell;
                    List<Unit> hit = _units.Where(u => u.Stats.IsAlive && Chebyshev(u.CurrentCell, center) <= ability.Radius).ToList();
                    if (ability.Effect == AbilityEffect.AreaDamage)
                    {
                        int damage = SpellPower(caster, Dice.RollDice(ability.DiceCount, ability.DiceSides) + ability.Bonus);
                        GameLog.Add($"{caster.Stats.Name}: {ability.Name} ({ability.DiceCount}k{ability.DiceSides}) = <color=#d0a0ff>{damage} obr. ({ability.DamageType})</color> dla {hit.Count} postaci.");
                        foreach (Unit u in hit) ApplyDamage(u, damage, false, MagicColor);
                    }
                    else
                    {
                        foreach (Unit u in hit)
                        {
                            u.SlowTurns = Mathf.Max(u.SlowTurns, ability.SlowTurns);
                            if (u.Visuals != null) u.Visuals.Flash(new Color(0.6f, 0.8f, 1f, 1f), 1f);
                            Fx.Popup(u.transform.position + Vector3.up * 1.2f, "Spowolniony", new Color(0.6f, 0.8f, 1f, 1f), 0.9f);
                        }
                        GameLog.Add($"{caster.Stats.Name}: {ability.Name} spowalnia {hit.Count} postaci na {ability.SlowTurns} tury.");
                    }
                    break;
                }
                case AbilityEffect.Rage:
                {
                    caster.RageTurns = ability.Turns;
                    Sfx.Play(SfxId.Roar, 0.6f);
                    if (caster.Visuals != null) caster.Visuals.Flash(new Color(1f, 0.3f, 0.2f, 1f), 1f);
                    Fx.Popup(caster.transform.position + Vector3.up * 1.2f, "Szał!", CritColor, 1.2f);
                    GameLog.Add($"{caster.Stats.Name} wpada w szał: +{ability.RollBonus} do ataku, −2 pancerza na {ability.Turns} tury.");
                    yield return new WaitForSeconds(0.3f);
                    break;
                }
                case AbilityEffect.Mark:
                {
                    target.MarkedBy = caster;
                    Sfx.Play(SfxId.Click, 0.6f);
                    if (target.Visuals != null) target.Visuals.Flash(new Color(1f, 0.85f, 0.3f, 1f), 1f);
                    Fx.Popup(target.transform.position + Vector3.up * 1.2f, "Oznaczony", CritColor, 1f);
                    GameLog.Add($"{caster.Stats.Name} oznacza zwierzynę: {target.Stats.Name} (+{ability.RollBonus} do ataków łowcy).");
                    yield return new WaitForSeconds(0.3f);
                    break;
                }
                case AbilityEffect.Focus:
                {
                    caster.FocusReady = true;
                    Sfx.Play(SfxId.Magic, 0.4f);
                    if (caster.Visuals != null) caster.Visuals.Flash(MagicColor, 1f);
                    Fx.Popup(caster.transform.position + Vector3.up * 1.2f, "Skupienie", MagicColor, 1f);
                    GameLog.Add($"{caster.Stats.Name} skupia się: następne zaklęcie za pół many.");
                    yield return new WaitForSeconds(0.3f);
                    break;
                }
                case AbilityEffect.ArcaneShield:
                {
                    caster.ShieldTurns = ability.Turns;
                    Sfx.Play(SfxId.Magic, 0.6f);
                    if (caster.Visuals != null) caster.Visuals.Flash(new Color(0.5f, 0.7f, 1f, 1f), 1f);
                    Fx.Popup(caster.transform.position + Vector3.up * 1.2f, $"+{ability.Bonus} pancerza", new Color(0.6f, 0.8f, 1f, 1f), 1f);
                    GameLog.Add($"{caster.Stats.Name}: Tarcza arkany, +{ability.Bonus} pancerza na {ability.Turns} tury.");
                    yield return new WaitForSeconds(0.3f);
                    break;
                }
                case AbilityEffect.Bless:
                {
                    caster.PlayTrigger("Item");
                    Sfx.Play(SfxId.Heal, 0.7f);
                    foreach (Unit ally in _units)
                    {
                        if (ally.IsEnemy != caster.IsEnemy || !ally.Stats.IsAlive) continue;
                        ally.BlessTurns = ability.Turns;
                        if (ally.Visuals != null) ally.Visuals.Flash(new Color(1f, 0.95f, 0.6f, 1f), 1f);
                        Fx.Popup(ally.transform.position + Vector3.up, $"+{ability.RollBonus} do ataku", new Color(1f, 0.92f, 0.55f, 1f), 0.9f);
                    }
                    GameLog.Add($"{caster.Stats.Name}: Błogosławieństwo, drużyna +{ability.RollBonus} do ataku na {ability.Turns} tury.");
                    yield return new WaitForSeconds(0.3f);
                    break;
                }
            }

            yield return new WaitForSeconds(0.5f);
            caster.ActionsLeft -= ability.ActionCost;
            Party.NotifyChanged();
            AfterAction();
        }

        /// Wynik ataku bronią, wyliczony przed animacją.
        private struct HitResult
        {
            public Weapon Weapon;
            public bool Dodged;
            public int D20;
            public int Modifier;
            public int Roll;
            public DamageBracket Bracket;
            public bool Crit;
            public int Dice;
            public int Damage;
        }

        /// Kara do wyniku za każdy wcześniejszy atak bronią w tej samej turze (2. atak -5, 3. atak -10).
        public const int FatiguePerAttack = 5;

        /// Składniki premii do trafienia (opanowanie, cecha, premia zdolności, KP celu, zmęczenie).
        /// Ta sama lista służy do rzutu i do podpowiedzi przy kursorze.
        public static List<KeyValuePair<string, int>> AttackParts(Unit attacker, Unit target, Weapon weapon, int rollBonus)
        {
            UnitStats a = attacker.Stats;
            var parts = new List<KeyValuePair<string, int>>
            {
                new KeyValuePair<string, int>($"Opanowanie ({weapon.Name})", a.MasteryFor(weapon)),
                new KeyValuePair<string, int>(weapon.Attribute, a.AttributeFor(weapon))
            };
            if (rollBonus != 0) parts.Add(new KeyValuePair<string, int>("Zdolność", rollBonus));
            if (attacker.RageTurns > 0) parts.Add(new KeyValuePair<string, int>("Szał", 3));
            if (attacker.BlessTurns > 0) parts.Add(new KeyValuePair<string, int>("Błogosławieństwo", 2));
            if (target != null && target.MarkedBy == attacker) parts.Add(new KeyValuePair<string, int>("Oznaczona zwierzyna", 2));
            if (target != null && BackstabApplies(attacker, target)) parts.Add(new KeyValuePair<string, int>("Cios w plecy", 5));
            if (target != null && target.Stats != null) parts.Add(new KeyValuePair<string, int>("KP celu", -Mathf.Max(0, target.Stats.Armor + target.ArmorFromEffects)));
            int fatigue = FatiguePerAttack * attacker.AttacksThisTurn;
            if (fatigue > 0) parts.Add(new KeyValuePair<string, int>($"Zmęczenie ({attacker.AttacksThisTurn + 1}. atak w turze)", -fatigue));
            return parts;
        }

        public static int AttackModifier(Unit attacker, Unit target, Weapon weapon, int rollBonus)
        {
            return AttackParts(attacker, target, weapon, rollBonus).Sum(p => p.Value);
        }

        /// Trafienie bronią wg zasad: unik → k20 + modyfikatory (1-20) → przedział broni → kryt → obrażenia.
        private static HitResult RollHit(Unit attacker, Unit target, Weapon weapon, int rollBonus)
        {
            UnitStats a = attacker.Stats;
            var hit = new HitResult { Weapon = weapon };
            if (Dice.Percent(target.Stats.DodgePct))
            {
                hit.Dodged = true;
                return hit;
            }

            hit.D20 = Dice.D20();
            hit.Modifier = AttackModifier(attacker, target, weapon, rollBonus);
            hit.Roll = Mathf.Clamp(hit.D20 + hit.Modifier, 1, 20);
            hit.Bracket = weapon.Lookup(hit.Roll);
            hit.Crit = Dice.Percent(a.CritPct + (BackstabApplies(attacker, target) ? 15 : 0));
            hit.Dice = hit.Crit ? hit.Bracket.Count * 2 : hit.Bracket.Count;
            hit.Damage = Mathf.Max(0, Dice.RollDice(hit.Dice, hit.Bracket.Sides) + hit.Bracket.Bonus + a.AttributeFor(weapon) / 3);
            return hit;
        }

        /// Ładowanie paska 1-20 (0.08 s na punkt wyniku: 20 → 1.6 s, 10 → 0.8 s, 1 → prawie od razu).
        private IEnumerator RollBar(Unit attacker, Unit target, HitResult hit)
        {
            string diceText = $"{hit.Dice}k{hit.Bracket.Sides}" + (hit.Bracket.Bonus > 0 ? $"+{hit.Bracket.Bonus}" : "");
            string detail = $"Przedział {hit.Bracket.Min}-{hit.Bracket.Max}: {diceText} = <b>{hit.Damage} obr.</b>";
            int damageBonus = attacker.Stats.AttributeFor(hit.Weapon) / 3;
            yield return _ui.PlayRoll($"{attacker.Stats.Name} → {target.Stats.Name}", hit.Weapon, damageBonus, hit.D20, hit.Modifier, hit.Roll, detail, hit.Crit);
        }

        /// Cios w plecy asasyna: pierwszy atak w walce (z ukrycia) albo cel stoi obok innego sojusznika atakującego.
        public static bool BackstabApplies(Unit attacker, Unit target)
        {
            if (attacker == null || target == null || attacker.Stats == null || !attacker.Stats.HasPassive(AbilityDb.BackstabId)) return false;
            if (!attacker.HasAttacked) return true;
            CombatManager cm = Instance;
            if (cm == null) return false;
            foreach (Unit u in cm._units)
            {
                if (u == attacker || u.IsEnemy != attacker.IsEnemy || !u.Stats.IsAlive) continue;
                if (Distance(u, target) <= 1) return true;
            }
            return false;
        }

        /// Moc zaklęć i modlitw: +3% za każdy punkt Inteligencji (AP).
        private static int SpellPower(Unit caster, int value)
        {
            int intelligence = caster.Stats.SkillValue("Inteligencja (AP)");
            return Mathf.RoundToInt(value * (1f + 0.03f * intelligence));
        }

        private static bool CanRiposte(Unit defender, Unit attacker)
        {
            return defender != null && attacker != null && defender.Stats.IsAlive && attacker.Stats.IsAlive &&
                   defender.Stats.HasPassive(AbilityDb.RiposteId) && !defender.RiposteUsed && Distance(defender, attacker) <= 1;
        }

        /// Darmowy kontratak po udanym uniku (Riposta fechmistrza).
        private IEnumerator RiposteRoutine(Unit defender, Unit attacker)
        {
            defender.RiposteUsed = true;
            Fx.Popup(defender.transform.position + Vector3.up * 1.3f, "Riposta!", CritColor, 1f);
            GameLog.Add($"{defender.Stats.Name} odpowiada ripostą!");
            yield return new WaitForSeconds(0.3f);

            int attacks = defender.AttacksThisTurn;
            defender.AttacksThisTurn = 0;
            Weapon weapon = defender.Stats.Weapon;
            HitResult hit = RollHit(defender, attacker, weapon, 0);
            defender.AttacksThisTurn = attacks;
            if (!hit.Dodged) yield return RollBar(defender, attacker, hit);

            defender.PlayTrigger("Slash");
            if (defender.Visuals != null) yield return defender.Visuals.Lunge(attacker.transform.position, () => ApplyHit(defender, attacker, hit));
            else ApplyHit(defender, attacker, hit);
        }

        private void ApplyHit(Unit attacker, Unit target, HitResult hit)
        {
            UnitStats a = attacker.Stats;
            UnitStats t = target.Stats;
            if (hit.Dodged)
            {
                Fx.Popup(target.transform.position + Vector3.up, "Unik!", MissColor, 1f);
                Sfx.Play(SfxId.Miss);
                GameLog.Add($"{t.Name} unika ataku ({a.Name}).");
                return;
            }

            GameLog.Add($"{a.Name} → {t.Name}: k20 {hit.D20} → {hit.Roll}{(hit.Crit ? ", <color=#f2cc73>KRYTYK</color>" : "")}: <color=#ff8070>{hit.Damage} obr.</color>");
            ApplyDamage(target, hit.Damage, hit.Crit, hit.Crit ? CritColor : DamageColor);
        }

        private void ApplyDamage(Unit target, int damage, bool crit, Color color)
        {
            target.Stats.Hp = Mathf.Max(0, target.Stats.Hp - damage);
            Fx.Popup(target.transform.position + Vector3.up, crit ? $"KRYTYK! -{damage}" : $"-{damage}", color, crit ? 1.5f : 1.15f);
            if (target.Visuals != null) target.Visuals.Flash(new Color(1f, 0.25f, 0.2f, 1f), 1f);
            target.PlayTrigger("Damage");
            IsometricCamera.Shake(crit ? 0.18f : 0.07f, crit ? 0.3f : 0.15f);
            Sfx.Play(crit ? SfxId.Crit : SfxId.Hit);

            if (!target.Stats.IsAlive) OnDeath(target);
            RefreshUi();
        }

        private void OnDeath(Unit unit)
        {
            unit.Kill();
            Sfx.Play(SfxId.Death, 0.5f);
            Fx.Popup(unit.transform.position + Vector3.up * 1.4f, unit.IsEnemy ? "Pokonany" : "Nieprzytomny", MissColor, 0.9f);
            GameLog.Add($"<color=#ff8070>{unit.Stats.Name} pada.</color>");

            if (unit.IsEnemy)
            {
                _xpPool += unit.Stats.XpReward;
                _loot.Merge(LootTables.Roll(unit.Stats.LootTable));
            }
        }

        // ------------------------------------------------------------------ AI

        private void RunEnemyAi()
        {
            if (_active == null || !_active.IsEnemy) return;

            _aiTimer -= Time.deltaTime;
            if (_aiTimer > 0f) return;

            if (_active.ActionsLeft <= 0)
            {
                EndTurn();
                return;
            }

            Unit target = NearestPartyMember(_active);
            if (target == null)
            {
                EndTurn();
                return;
            }

            int range = _active.Stats.MaxAttackRange;
            if (Distance(_active, target) <= range)
            {
                StartCoroutine(AttackRoutine(_active, target, 0, 1));
                return;
            }

            List<Vector2Int> route = RouteIntoRange(_active, target, range);
            if (route.Count == 0)
            {
                _active.ActionsLeft = 0;
                EndTurn();
                return;
            }

            if (route.Count > _active.CombatMoveRange) route = route.GetRange(0, _active.CombatMoveRange);
            StartCoroutine(MoveRoutine(_active, route));
        }

        private Unit NearestPartyMember(Unit from)
        {
            Unit best = null;
            int bestScore = int.MaxValue;
            foreach (Unit u in _units)
            {
                if (u.IsEnemy || !u.Stats.IsAlive) continue;
                // Bliżej = lepiej; ranni są kuszącym celem
                int score = Distance(from, u) * 10 + u.Stats.Hp / 4;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = u;
                }
            }
            return best;
        }

        /// Najkrótsza trasa do pola, z którego cel jest w zasięgu (wręcz: sąsiednie pole).
        private List<Vector2Int> RouteIntoRange(Unit unit, Unit target, int range)
        {
            IsoMap map = IsoWorld.Instance.Map;
            HashSet<Vector2Int> occupied = OccupiedCellsExcept(unit);
            List<Vector2Int> best = null;

            foreach (Vector2Int d in Directions)
            {
                Vector2Int cell = target.CurrentCell + d;
                if (!map.IsWalkable(cell) || occupied.Contains(cell)) continue;

                List<Vector2Int> route = map.FindPath(unit.CurrentCell, cell, occupied);
                if (route.Count > 0 && (best == null || route.Count < best.Count)) best = route;
            }

            if (best == null) return new List<Vector2Int>();
            if (range <= 1) return best;

            // Broń dystansowa: zatrzymaj się na pierwszym polu w zasięgu
            for (int i = 0; i < best.Count; i++)
            {
                if (Chebyshev(best[i], target.CurrentCell) <= range) return best.GetRange(0, i + 1);
            }
            return best;
        }

        // ------------------------------------------------------------------ koniec walki

        private bool CheckEnd()
        {
            bool enemiesLeft = _units.Any(u => u.IsEnemy && u.Stats.IsAlive);
            bool partyLeft = _units.Any(u => !u.IsEnemy && u.Stats.IsAlive);
            if (enemiesLeft && partyLeft) return false;

            _phase = Phase.Finished;
            _active = null;
            _mode = Mode.None;
            _victory = !enemiesLeft;
            IsoWorld.Instance.ClearHighlights();
            _ui.SetMode("");

            if (_victory)
            {
                Sfx.Play(SfxId.Victory);
                Fx.Banner("Zwycięstwo!", new Color(1f, 0.85f, 0.3f, 1f), 2f);
                _ui.ShowResult($"<b>Zwycięstwo!</b>\n<size=22>+{_xpPool} PD dla drużyny\nŁup: {_loot.Describe()}</size>", "Zbierz łup");
            }
            else
            {
                Sfx.Play(SfxId.Defeat);
                _ui.ShowResult("<b>Drużyna poległa...</b>", "Spróbuj ponownie");
            }
            return true;
        }

        private void Finish()
        {
            if (_phase != Phase.Finished) return;

            if (!_victory)
            {
                GameFlow.Restart();
                return;
            }

            foreach (Unit unit in _units)
            {
                if (unit == null) continue;
                if (unit.IsEnemy)
                {
                    StartCoroutine(FadeAndDestroy(unit));
                    continue;
                }

                if (!unit.Stats.IsAlive) unit.Revive(1);
                unit.enabled = true;
                Orbs.RecoverAfterCombat(unit.Stats);
            }

            InCombat = false;
            _phase = Phase.None;
            _units.Clear();
            _ui.Show(false);
            IsoWorld.Instance.ClearHighlights();

            Party.GiveXp(_xpPool, true);
            if (_loot.Gold > 0) Party.GiveGold(_loot.Gold);
            foreach (ItemStack stack in _loot.Items) Party.GiveItem(stack.Def, stack.Count);
            if (!_loot.IsEmpty) GameLog.Add($"Łup: {_loot.Describe()}");
            if (_group != null) _group.MarkDefeated();
            _group = null;

            // Po walce sterujemy znowu postacią sprzed walki
            PartyMember leader = Party.Leader;
            if (leader != null)
            {
                Selection.Select(leader);
                FocusCamera(leader.transform);
            }
        }

        private static IEnumerator FadeAndDestroy(Unit unit)
        {
            yield return new WaitForSeconds(0.3f);
            if (unit != null && unit.Visuals != null) yield return unit.Visuals.FadeOut(0.8f);
            if (unit != null) Destroy(unit.gameObject);
        }

        // ------------------------------------------------------------------ podświetlenia i pomocnicze

        /// Podświetla: aktywną postać, zasięg ruchu ze ścieżką pod kursorem, cele ataku lub zdolności.
        private void RefreshHighlights()
        {
            IsoWorld iso = IsoWorld.Instance;
            iso.ClearHighlights();
            if (_active == null) return;

            iso.SetHighlight(_active.CurrentCell, HighlightKind.Selected);
            if (_phase != Phase.PlayerTurn || _active.ActionsLeft <= 0) return;

            HashSet<Vector2Int> occupied = OccupiedCellsExcept(_active);
            Vector2Int hover = iso.MouseCell();
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (_mode == Mode.None || _mode == Mode.Move)
            {
                HashSet<Vector2Int> reach = Reachable(_active.CurrentCell, occupied, _active.CombatMoveRange);
                foreach (Vector2Int cell in reach) iso.SetHighlight(cell, HighlightKind.Move);

                if (!overUi && reach.Contains(hover))
                {
                    foreach (Vector2Int step in iso.Map.FindPath(_active.CurrentCell, hover, occupied))
                    {
                        iso.SetHighlight(step, HighlightKind.Path);
                    }
                }
            }

            if (_mode == Mode.None || _mode == Mode.Attack)
            {
                int range = _active.Stats.MaxAttackRange;
                foreach (Unit u in _units)
                {
                    if (u.IsEnemy && u.Stats.IsAlive && Distance(_active, u) <= range) iso.SetHighlight(u.CurrentCell, HighlightKind.Attack);
                }
            }

            if (_mode == Mode.Ability && _ability != null)
            {
                int range = AbilityRange(_active, _ability);
                bool enemies = _ability.Target == AbilityTarget.Enemy;
                foreach (Unit u in _units)
                {
                    if (!u.Stats.IsAlive || u.IsEnemy != enemies || Distance(_active, u) > range) continue;
                    iso.SetHighlight(u.CurrentCell, enemies ? HighlightKind.Attack : HighlightKind.Ally);
                }
            }
        }

        /// Pola osiągalne w `range` krokach (BFS, bez ścinania rogów, omija zajęte).
        private static HashSet<Vector2Int> Reachable(Vector2Int start, ISet<Vector2Int> occupied, int range)
        {
            IsoMap map = IsoWorld.Instance.Map;
            var distance = new Dictionary<Vector2Int, int> { [start] = 0 };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                Vector2Int c = queue.Dequeue();
                int d = distance[c];
                if (d >= range) continue;

                foreach (Vector2Int dir in Directions)
                {
                    Vector2Int n = c + dir;
                    if (distance.ContainsKey(n) || !map.IsWalkable(n) || occupied.Contains(n)) continue;

                    bool diagonal = dir.x != 0 && dir.y != 0;
                    if (diagonal && (!map.IsWalkable(new Vector2Int(c.x + dir.x, c.y)) || !map.IsWalkable(new Vector2Int(c.x, c.y + dir.y)))) continue;

                    distance[n] = d + 1;
                    queue.Enqueue(n);
                }
            }

            distance.Remove(start);
            return new HashSet<Vector2Int>(distance.Keys);
        }

        private Unit UnitAtCursor()
        {
            foreach (Collider2D hit in Physics2D.OverlapPointAll(IsoWorld.MouseWorld()))
            {
                Unit unit = hit.GetComponentInParent<Unit>();
                if (unit != null && _units.Contains(unit) && unit.Stats.IsAlive) return unit;
            }

            // Klik na pole, na którym stoi postać (np. obok sprite'a)
            Vector2Int cell = IsoWorld.Instance.MouseCell();
            return _units.FirstOrDefault(u => u.Stats.IsAlive && u.CurrentCell == cell);
        }

        private HashSet<Vector2Int> OccupiedCellsExcept(Unit self)
        {
            var occupied = new HashSet<Vector2Int>();
            foreach (Unit u in _units)
            {
                if (u != self && u.Stats.IsAlive) occupied.Add(u.CurrentCell);
            }
            return occupied;
        }

        private static int Distance(Unit a, Unit b) => Chebyshev(a.CurrentCell, b.CurrentCell);

        private static int Chebyshev(Vector2Int a, Vector2Int b) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));

        private static void FocusCamera(Transform target)
        {
            if (IsometricCamera.Instance != null) IsometricCamera.Instance.SetTarget(target);
        }
    }
}
