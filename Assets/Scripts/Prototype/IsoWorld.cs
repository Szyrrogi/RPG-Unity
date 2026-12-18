using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace RPG.Prototype
{
    /// Rodzaj podświetlenia pola.
    public enum HighlightKind { Move, Path, Attack, Ally, Hover, Selected }

    /// Logika świata izometrycznego. Siatka, ziemia i rekwizyty są obiektami w scenie.
    /// Tu jest mapa przejść, konwersja współrzędnych i podświetlanie pól.
    public class IsoWorld : MonoBehaviour
    {
        public static IsoWorld Instance { get; private set; }

        public static readonly Vector2Int None = new Vector2Int(int.MinValue, int.MinValue);

        public IsoMap Map { get; private set; }

        private Grid _grid;
        private Tilemap _ground;
        private Tilemap _highlight;
        private readonly Dictionary<HighlightKind, TileBase> _tiles = new Dictionary<HighlightKind, TileBase>();

        private void Awake()
        {
            Instance = this;
            _grid = GetComponentInChildren<Grid>();

            // "Przeszkody": niewidoczna warstwa z polami nie do przejścia (np. rzeka)
            Tilemap obstacles = null;
            foreach (Tilemap map in GetComponentsInChildren<Tilemap>())
            {
                if (map.name == "Ziemia") _ground = map;
                else if (map.name == "Podswietlenie") _highlight = map;
                else if (map.name == "Przeszkody") obstacles = map;
            }

            BoundsInt bounds = _ground.cellBounds;
            Map = new IsoMap(bounds.xMax, bounds.yMax);

            // Pola bez podłogi (poza wnętrzem budynku) i przeszkody są nie do przejścia
            for (int x = 0; x < bounds.xMax; x++)
            {
                for (int y = 0; y < bounds.yMax; y++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    if (!_ground.HasTile(cell) || (obstacles != null && obstacles.HasTile(cell))) Map.SetBlocked(new Vector2Int(x, y), true);
                }
            }

            foreach (IsoProp prop in GetComponentsInChildren<IsoProp>())
            {
                if (prop.BlocksMovement) Map.SetBlocked(WorldToCell(prop.transform.position), true);
            }
        }

        public Vector3 CellToWorld(Vector2Int cell)
        {
            return _grid.GetCellCenterWorld(ToV3(cell));
        }

        public Vector2Int WorldToCell(Vector3 world)
        {
            Vector3Int c = _grid.WorldToCell(world);
            return new Vector2Int(c.x, c.y);
        }

        public static Vector3 MouseWorld()
        {
            Camera cam = Camera.main;
            if (cam == null || Mouse.current == null) return Vector3.zero;

            Vector2 screen = Mouse.current.position.ReadValue();
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            world.z = 0f;
            return world;
        }

        /// Komórka pod kursorem myszy (None, gdy brak kamery lub myszy).
        public Vector2Int MouseCell()
        {
            if (Camera.main == null || Mouse.current == null) return None;
            return WorldToCell(MouseWorld());
        }

        public void SetHighlight(Vector2Int cell, HighlightKind kind)
        {
            if (!Map.InBounds(cell)) return;
            _highlight.SetTile(ToV3(cell), TileFor(kind));
        }

        public void ClearHighlights()
        {
            _highlight.ClearAllTiles();
        }

        private TileBase TileFor(HighlightKind kind)
        {
            if (_tiles.TryGetValue(kind, out TileBase existing)) return existing;

            Color fill;
            Color line;
            switch (kind)
            {
                case HighlightKind.Move:
                    fill = new Color(0.3f, 0.6f, 1f, 0.28f);
                    line = new Color(0.5f, 0.8f, 1f, 0.8f);
                    break;
                case HighlightKind.Path:
                    fill = new Color(1f, 0.9f, 0.3f, 0.45f);
                    line = new Color(1f, 0.95f, 0.6f, 1f);
                    break;
                case HighlightKind.Attack:
                    fill = new Color(1f, 0.2f, 0.2f, 0.45f);
                    line = new Color(1f, 0.5f, 0.4f, 1f);
                    break;
                case HighlightKind.Ally:
                    fill = new Color(0.3f, 0.95f, 0.4f, 0.4f);
                    line = new Color(0.6f, 1f, 0.6f, 1f);
                    break;
                case HighlightKind.Selected:
                    fill = new Color(0.95f, 0.8f, 0.2f, 0.4f);
                    line = new Color(1f, 0.9f, 0.4f, 1f);
                    break;
                default:
                    fill = new Color(1f, 1f, 1f, 0.18f);
                    line = new Color(1f, 1f, 1f, 0.75f);
                    break;
            }

            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = ProceduralSprites.Diamond(fill, line);
            tile.colliderType = Tile.ColliderType.None;
            _tiles[kind] = tile;
            return tile;
        }

        private static Vector3Int ToV3(Vector2Int c) => new Vector3Int(c.x, c.y, 0);
    }
}
