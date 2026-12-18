using System.Collections.Generic;
using UnityEngine;

namespace RPG.Prototype
{
    /// Postać poruszająca się krok po kroku po komórkach siatki izometrycznej.
    public abstract class GridWalker : MonoBehaviour
    {
        [SerializeField] protected float speed = 3.2f;

        protected readonly List<Vector2Int> Path = new List<Vector2Int>();

        public bool IsStepping { get; private set; }
        public Vector2Int CurrentCell { get; private set; }
        public bool IsIdle => !IsStepping && Path.Count == 0;
        public int PendingSteps => Path.Count;

        private Vector2Int _stepCell;

        /// Postać stoi w scenie, więc bieżącą komórkę wyliczamy z jej pozycji.
        protected virtual void Start()
        {
            CurrentCell = IsoWorld.Instance.WorldToCell(transform.position);
        }

        public void Place(Vector2Int cell)
        {
            CurrentCell = cell;
            IsStepping = false;
            Path.Clear();
            transform.position = IsoWorld.Instance.CellToWorld(cell);
        }

        /// Nowa trasa do celu (omija komórki z `occupied`). Jeśli postać właśnie wchodzi w krok, trasa zaczyna się od tego kroku.
        protected void RouteTo(Vector2Int goal, ISet<Vector2Int> occupied = null)
        {
            IsoWorld world = IsoWorld.Instance;
            Vector2Int from = IsStepping ? _stepCell : CurrentCell;
            Path.Clear();
            Path.AddRange(world.Map.FindPath(from, goal, occupied));
        }

        /// Ustawia gotową trasę (np. z walki). Trasa zaczyna się od bieżącej komórki.
        public void SetRoute(IList<Vector2Int> route)
        {
            Path.Clear();
            Path.AddRange(route);
        }

        public void CancelRoute()
        {
            Path.Clear();
        }

        /// Wywoływać co klatkę (z Update podklasy albo z walki).
        public void Walk()
        {
            IsoWorld world = IsoWorld.Instance;

            if (!IsStepping && Path.Count > 0)
            {
                _stepCell = Path[0];
                Path.RemoveAt(0);
                IsStepping = true;
            }

            if (!IsStepping) return;

            Vector3 target = world.CellToWorld(_stepCell);
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);

            if ((transform.position - target).sqrMagnitude < 1e-6f)
            {
                transform.position = target;
                CurrentCell = _stepCell;
                IsStepping = false;
                OnCellReached(CurrentCell);
            }
        }

        protected virtual void OnCellReached(Vector2Int cell)
        {
        }
    }
}
