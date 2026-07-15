using UnityEngine;

namespace SpartaDefense.Grid
{
    /// <summary>
    /// Owns the invisible logical battlefield grid: dimensions, world positions and
    /// per-cell occupancy. This class is pure game logic (no rendering); a separate
    /// presentation component draws the floor slots. Units never move between cells,
    /// so a simple 2D occupancy matrix is all that is required.
    ///
    /// Convention: lane 0 is the top row (Y decreases as lane increases) and
    /// column 0 is the leftmost column (X increases as column increases).
    /// <see cref="gridOrigin"/> marks the world-space center of cell (0, 0).
    /// </summary>
    public sealed class GridManager : MonoBehaviour
    {
        [SerializeField, Min(1)] private int rows = 5;
        [SerializeField, Min(1)] private int columns = 9;
        [SerializeField, Min(0.1f)] private float cellSize = 1.6f;
        [Tooltip("World-space center of cell (lane 0, column 0). Defaults to this transform if left empty.")]
        [SerializeField] private Transform gridOrigin;

        /// <summary>Occupancy matrix indexed as [lane, column]. Null means the cell is free.</summary>
        private GameObject[,] _occupants;

        public int Rows => rows;
        public int Columns => columns;
        public float CellSize => cellSize;

        private Vector2 OriginPosition => gridOrigin != null ? (Vector2)gridOrigin.position : (Vector2)transform.position;

        private void Awake()
        {
            EnsureInitialized();
        }

        /// <summary>
        /// Guarantees the occupancy matrix exists. Called from Awake and defensively from
        /// every occupancy accessor so the grid is safe to query even before Awake runs
        /// (e.g. from editor tooling or systems initialized in a different order).
        /// </summary>
        private void EnsureInitialized()
        {
            if (_occupants == null || _occupants.GetLength(0) != rows || _occupants.GetLength(1) != columns)
            {
                _occupants = new GameObject[rows, columns];
            }
        }

        /// <summary>Returns true if the given lane/column pair is inside the grid bounds.</summary>
        public bool IsValidCell(int lane, int column)
        {
            return lane >= 0 && lane < rows && column >= 0 && column < columns;
        }

        /// <summary>World-space center of the requested cell.</summary>
        public Vector2 GetWorldPosition(int lane, int column)
        {
            Vector2 origin = OriginPosition;
            return new Vector2(origin.x + column * cellSize, origin.y - lane * cellSize);
        }

        /// <summary>
        /// Converts a <see cref="GridCell"/> into its world position. Match requested signature.
        /// </summary>
        public Vector2 CellToWorld(GridCell cell)
        {
            return GetWorldPosition(cell.Lane, cell.Column);
        }

        /// <summary>Builds a <see cref="GridCell"/> value for the requested coordinates.</summary>
        public GridCell GetCell(int lane, int column)
        {
            return new GridCell(lane, column, GetWorldPosition(lane, column));
        }

        /// <summary>
        /// Converts a world position (e.g. a mouse click) into the nearest cell.
        /// Returns false if the resulting cell falls outside the grid.
        /// </summary>
        public bool TryGetCellFromWorld(Vector2 worldPosition, out GridCell cell)
        {
            Vector2 origin = OriginPosition;
            int column = Mathf.RoundToInt((worldPosition.x - origin.x) / cellSize);
            int lane = Mathf.RoundToInt((origin.y - worldPosition.y) / cellSize);

            if (!IsValidCell(lane, column))
            {
                cell = default;
                return false;
            }

            cell = GetCell(lane, column);
            return true;
        }

        /// <summary>True when a unit currently occupies the cell.</summary>
        public bool IsOccupied(int lane, int column)
        {
            EnsureInitialized();
            return IsValidCell(lane, column) && _occupants[lane, column] != null;
        }

        /// <summary>
        /// Registers a unit in the cell. Returns false if the cell is invalid or already
        /// taken, leaving the grid untouched so callers can cancel the placement.
        /// </summary>
        public bool PlaceSpartan(int lane, int column, GameObject unit)
        {
            EnsureInitialized();
            if (unit == null || !IsValidCell(lane, column) || _occupants[lane, column] != null)
            {
                return false;
            }

            _occupants[lane, column] = unit;
            return true;
        }

        /// <summary>
        /// Places a unit using a GridCell argument. Match requested signature.
        /// </summary>
        public bool PlaceUnit(GridCell cell, GameObject unit)
        {
            return PlaceSpartan(cell.Lane, cell.Column, unit);
        }

        /// <summary>Frees the cell (e.g. when a unit dies).</summary>
        public void RemoveSpartan(int lane, int column)
        {
            EnsureInitialized();
            if (IsValidCell(lane, column))
            {
                _occupants[lane, column] = null;
            }
        }

        /// <summary>Returns the unit occupying the cell, or null if it is free/invalid.</summary>
        public GameObject GetSpartan(int lane, int column)
        {
            EnsureInitialized();
            return IsValidCell(lane, column) ? _occupants[lane, column] : null;
        }

#if UNITY_EDITOR
        // Editor-only visualization of the logical grid to help scene authoring.
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0f, 1f, 0.6f, 0.5f);
            for (int lane = 0; lane < rows; lane++)
            {
                for (int column = 0; column < columns; column++)
                {
                    Vector2 center = GetWorldPosition(lane, column);
                    Gizmos.DrawWireCube(center, new Vector3(cellSize, cellSize, 0f));
                }
            }
        }
#endif
    }
}
