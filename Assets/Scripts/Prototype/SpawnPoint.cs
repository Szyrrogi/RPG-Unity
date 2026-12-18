using UnityEngine;

namespace RPG.Prototype
{
    /// Punkt wejścia do sceny (np. "z_karczmy" przed drzwiami). Pola dla kolejnych członków drużyny:
    /// pierwsze dla prowadzącego, dalej dla reszty.
    public class SpawnPoint : MonoBehaviour
    {
        [SerializeField] private string spawnId;
        [SerializeField] private int[] cellsX = new int[0];
        [SerializeField] private int[] cellsY = new int[0];

        public string Id => spawnId;
        public int CellCount => Mathf.Min(cellsX.Length, cellsY.Length);
        public Vector2Int Cell(int index) => new Vector2Int(cellsX[index], cellsY[index]);
    }
}
