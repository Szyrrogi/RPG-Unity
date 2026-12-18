using System.Collections.Generic;
using UnityEngine;

namespace RPG.Prototype
{
    /// Logika siatki: które komórki są przejściowe i wyszukiwanie ścieżki (A*, 8 kierunków).
    public class IsoMap
    {
        private static readonly Vector2Int[] Directions =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        private readonly bool[,] _blocked;

        public int Width { get; }
        public int Height { get; }

        public IsoMap(int width, int height)
        {
            Width = width;
            Height = height;
            _blocked = new bool[width, height];
        }

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height;

        public bool IsWalkable(Vector2Int c) => InBounds(c) && !_blocked[c.x, c.y];

        public void SetBlocked(Vector2Int c, bool blocked)
        {
            if (InBounds(c)) _blocked[c.x, c.y] = blocked;
        }

        /// Najbliższa przejściowa komórka w promieniu `maxRadius`. Zwraca `c`, jeśli nic nie ma.
        public Vector2Int NearestWalkable(Vector2Int c, int maxRadius)
        {
            if (IsWalkable(c)) return c;

            for (int r = 1; r <= maxRadius; r++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    for (int dy = -r; dy <= r; dy++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;
                        var n = new Vector2Int(c.x + dx, c.y + dy);
                        if (IsWalkable(n)) return n;
                    }
                }
            }
            return c;
        }

        /// Ścieżka od `start` do `goal` bez komórki startowej. Pusta, gdy brak drogi.
        /// `occupied` to komórki zajęte przez inne postacie (traktowane jak przeszkoda).
        public List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal, ISet<Vector2Int> occupied = null)
        {
            var result = new List<Vector2Int>();
            if (start == goal || !IsWalkable(goal) || !IsWalkable(start)) return result;
            if (occupied != null && occupied.Contains(goal)) return result;

            var open = new List<Vector2Int> { start };
            var closed = new HashSet<Vector2Int>();
            var cost = new Dictionary<Vector2Int, float> { [start] = 0f };
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();

            while (open.Count > 0)
            {
                int bestIndex = 0;
                float bestF = float.MaxValue;
                for (int i = 0; i < open.Count; i++)
                {
                    float f = cost[open[i]] + Heuristic(open[i], goal);
                    if (f < bestF)
                    {
                        bestF = f;
                        bestIndex = i;
                    }
                }

                Vector2Int current = open[bestIndex];
                open.RemoveAt(bestIndex);

                if (current == goal)
                {
                    for (Vector2Int c = goal; c != start; c = cameFrom[c])
                    {
                        result.Add(c);
                    }
                    result.Reverse();
                    return result;
                }

                closed.Add(current);

                foreach (Vector2Int d in Directions)
                {
                    Vector2Int n = current + d;
                    if (closed.Contains(n) || !IsWalkable(n)) continue;
                    if (occupied != null && occupied.Contains(n)) continue;

                    bool diagonal = d.x != 0 && d.y != 0;
                    if (diagonal &&
                        (!IsWalkable(new Vector2Int(current.x + d.x, current.y)) ||
                         !IsWalkable(new Vector2Int(current.x, current.y + d.y))))
                    {
                        continue; // bez ścinania rogów
                    }

                    float g = cost[current] + (diagonal ? 1.414f : 1f);
                    if (!cost.TryGetValue(n, out float old) || g < old)
                    {
                        cost[n] = g;
                        cameFrom[n] = current;
                        if (!open.Contains(n)) open.Add(n);
                    }
                }
            }

            return result;
        }

        private static float Heuristic(Vector2Int a, Vector2Int b)
        {
            int dx = Mathf.Abs(a.x - b.x);
            int dy = Mathf.Abs(a.y - b.y);
            return Mathf.Max(dx, dy) + 0.414f * Mathf.Min(dx, dy);
        }
    }
}
