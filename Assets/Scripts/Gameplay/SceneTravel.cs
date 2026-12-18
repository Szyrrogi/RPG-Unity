using System.Linq;
using UnityEngine;
using RPG.Prototype;

namespace RPG.Gameplay
{
    /// Przejścia między scenami: zapamiętuje punkt wejścia, a po wczytaniu nowej sceny
    /// ustawia tam drużynę (przed Start postaci, więc od razu stoją na właściwych polach).
    public static class SceneTravel
    {
        public static string PendingSpawn { get; private set; }

        public static void Go(string sceneName, string spawnId)
        {
            PendingSpawn = spawnId;
            GameFlow.LoadScene(sceneName);
        }

        public static void Clear()
        {
            PendingSpawn = null;
        }

        /// Wywoływane z GameSession.Awake.
        public static void ApplyArrival()
        {
            if (string.IsNullOrEmpty(PendingSpawn)) return;
            string id = PendingSpawn;
            PendingSpawn = null;

            SpawnPoint spawn = Object.FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None).FirstOrDefault(s => s.Id == id);
            Grid grid = Object.FindFirstObjectByType<Grid>();
            if (spawn == null || grid == null || spawn.CellCount == 0)
            {
                Debug.LogWarning($"Brak punktu wejścia '{id}' w scenie.");
                return;
            }

            var members = Object.FindObjectsByType<PartyMember>(FindObjectsSortMode.None).OrderBy(m => m.Order).ToList();
            for (int i = 0; i < members.Count; i++)
            {
                Vector2Int cell = spawn.Cell(Mathf.Min(i, spawn.CellCount - 1));
                members[i].transform.position = grid.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));
            }

            Camera cam = Camera.main;
            if (cam != null && members.Count > 0)
            {
                Vector3 p = members[0].transform.position;
                cam.transform.position = new Vector3(p.x, p.y + 0.4f, cam.transform.position.z);
            }
        }
    }
}
