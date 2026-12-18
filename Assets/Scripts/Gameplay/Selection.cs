using System;
using RPG.Combat;
using RPG.Prototype;

namespace RPG.Gameplay
{
    /// Wybrana postać drużyny (jak w BG3): jej portret, hotbar i ekwipunek są pokazywane w interfejsie.
    /// Poza walką wybór = przejęcie sterowania (kamera przechodzi na postać i to nią się chodzi).
    /// W walce wybór przechodzi na postać, która ma turę.
    public static class Selection
    {
        private static Unit _current;

        public static event Action Changed;

        public static Unit Current
        {
            get
            {
                if (_current == null || _current.Stats == null)
                {
                    Unit leader = Party.Leader;
                    if (leader != null && leader != _current)
                    {
                        _current = leader;
                        if (leader.Stats != null) Changed?.Invoke();
                    }
                }
                return _current;
            }
        }

        public static void Select(Unit unit)
        {
            if (unit == null || unit.IsEnemy || unit.Stats == null) return;

            bool inCombat = CombatManager.Instance != null && CombatManager.Instance.InCombat;
            if (!inCombat && unit is PartyMember member && unit.Stats.IsAlive) PartyMember.TakeControl(member);

            if (unit == _current) return;
            _current = unit;
            Changed?.Invoke();
        }

        public static void Reset()
        {
            _current = null;
        }
    }
}
