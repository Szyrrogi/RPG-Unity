using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using RPG.Prototype;
using RPG.Rules;
using Object = UnityEngine.Object;

namespace RPG.Gameplay
{
    /// Wspólny stan drużyny: członkowie, złoto, przedmioty i doświadczenie.
    public static class Party
    {
        public const int StartingGold = 25;

        public static int Gold { get; private set; } = StartingGold;

        /// Wywoływane po każdej zmianie złota, przedmiotów albo PD.
        public static event Action Changed;

        public static void Reset()
        {
            Gold = StartingGold;
        }

        /// Postać, którą gracz teraz steruje (kamera, dialogi, testy umiejętności).
        public static PartyMember Leader => PartyMember.Controlled;

        public static List<Unit> Members()
        {
            return Object.FindObjectsByType<Unit>(FindObjectsSortMode.None)
                .Where(u => !u.IsEnemy && u.Stats != null)
                .OrderBy(u => u is PartyMember member ? member.Order : 100)
                .ThenBy(u => u.name)
                .ToList();
        }

        /// Komórki żywych wrogów (przeszkody dla ścieżek drużyny).
        public static HashSet<Vector2Int> EnemyCells()
        {
            var cells = new HashSet<Vector2Int>();
            foreach (Unit u in Object.FindObjectsByType<Unit>(FindObjectsSortMode.None))
            {
                if (u.IsEnemy && u.Stats != null && u.Stats.IsAlive) cells.Add(u.CurrentCell);
            }
            return cells;
        }

        public static int CountItem(string id)
        {
            return Members().Sum(m => Inventory.Count(m.Stats, id));
        }

        public static bool RemoveItem(string id, int count)
        {
            if (CountItem(id) < count) return false;
            int left = count;
            foreach (Unit member in Members())
            {
                left -= Inventory.Remove(member.Stats, id, left);
                if (left <= 0) break;
            }
            NotifyChanged();
            return true;
        }

        /// Daje przedmiot liderowi (z napisem nad głową).
        public static void GiveItem(ItemDef def, int count, Vector3? popupAt = null)
        {
            PartyMember leader = Leader;
            if (def == null || leader == null || leader.Stats == null) return;

            Inventory.Add(leader.Stats, def, count);
            Vector3 at = popupAt ?? leader.transform.position;
            Fx.Popup(at + Vector3.up * 0.8f, count > 1 ? $"+ {def.Name} x{count}" : $"+ {def.Name}", new Color(1f, 0.9f, 0.5f, 1f), 0.9f);
            NotifyChanged();
        }

        public static void GiveGold(int amount, Vector3? popupAt = null)
        {
            if (amount <= 0) return;
            Gold += amount;
            PartyMember leader = Leader;
            Vector3 at = popupAt ?? (leader != null ? leader.transform.position : Vector3.zero);
            Fx.Popup(at + Vector3.up * 1.1f, $"+{amount} zł", new Color(1f, 0.85f, 0.25f, 1f), 1f);
            Sfx.Play(SfxId.Coin);
            NotifyChanged();
        }

        public static bool SpendGold(int amount)
        {
            if (Gold < amount) return false;
            Gold -= amount;
            Sfx.Play(SfxId.Coin);
            NotifyChanged();
            return true;
        }

        /// PD dla drużyny. `split` = podzielone równo między żywych (walka); inaczej każdy dostaje całość (zadania).
        public static void GiveXp(int amount, bool split)
        {
            if (amount <= 0) return;
            List<Unit> alive = Members().Where(m => m.Stats.IsAlive).ToList();
            if (alive.Count == 0) return;

            int each = split ? Mathf.Max(1, amount / alive.Count) : amount;
            foreach (Unit member in alive)
            {
                int levels = member.Stats.AddXp(each);
                Fx.Popup(member.transform.position + Vector3.up * 1.3f, $"+{each} PD", new Color(0.55f, 0.75f, 1f, 1f), 0.8f);
                if (levels > 0)
                {
                    Fx.Banner($"{member.Stats.Name} awansuje na poziom {member.Stats.Level}!", new Color(1f, 0.85f, 0.3f, 1f), 2.4f);
                    Fx.Popup(member.transform.position + Vector3.up * 1.7f, "AWANS!", new Color(1f, 0.85f, 0.3f, 1f), 1.4f);
                    Sfx.Play(SfxId.LevelUp);
                }
            }
            NotifyChanged();
        }

        public static void NotifyChanged()
        {
            Changed?.Invoke();
        }
    }
}
