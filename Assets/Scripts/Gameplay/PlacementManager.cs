using System;
using SpartaDefense.Economy;
using SpartaDefense.Grid;
using SpartaDefense.Units;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SpartaDefense.Gameplay
{
    /// <summary>
    /// Coordinates unit placement flow: handles card selection, mouse-to-grid raycasting,
    /// real-time ghost previews (valid green / invalid red), placement validation (money, occupancy),
    /// spawning, spending unit cost, and clearing selection.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlacementManager : MonoBehaviour
    {
        public static PlacementManager Instance { get; private set; }

        [Header("System References")]
        [SerializeField] private GridManager grid;
        [SerializeField] private MoneyManager moneyManager;
        [Tooltip("Camera used to convert screen clicks to world space. Defaults to Camera.main.")]
        [SerializeField] private Camera worldCamera;

        [Header("Preview Customization")]
        [SerializeField] private Color validColor = new Color(0f, 1f, 0f, 1f);
        [SerializeField] private Color invalidColor = new Color(1f, 0f, 0f, 0.5f);

        private UnitData _selected;
        private GameObject _previewInstance;
        private SpriteRenderer _previewRenderer;

        // --- State events ---
        public event Action<UnitData> OnUnitSelected;
        public event Action<UnitData> OnUnitPlaced;
        public event Action OnSelectionCleared;

        public UnitData Selected => _selected;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (worldCamera == null)
            {
                worldCamera = Camera.main;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            DestroyPreview();
        }

        /// <summary>Arms the given unit for placement if the player can afford it.</summary>
        public void SelectUnit(UnitData data)
        {
            if (data == null)
            {
                return;
            }

            if (moneyManager == null || !moneyManager.CanAfford(data.Cost))
            {
                Debug.LogWarning("Not Enough Money");
                return;
            }

            _selected = data;
            
            // Log exactly as requested
            Debug.Log($"Selected {_selected.DisplayName}");

            CreatePreview();
            OnUnitSelected?.Invoke(_selected);
        }

        /// <summary>Cancels the current selection without spending money.</summary>
        public void ClearSelection()
        {
            if (_selected != null)
            {
                Debug.Log("Selection Cancelled");
            }

            _selected = null;
            DestroyPreview();
            OnSelectionCleared?.Invoke();
        }

        private void Update()
        {
            if (_selected == null || Mouse.current == null || Keyboard.current == null)
            {
                return;
            }

            // Right-click or ESC cancels selection
            if (Mouse.current.rightButton.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ClearSelection();
                return;
            }

            UpdatePreview();

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                // Ignore clicks that land on UI (e.g. the card bar itself)
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                {
                    return;
                }

                TryPlaceAtMouse();
            }
        }

        private void TryPlaceAtMouse()
        {
            if (grid == null || worldCamera == null)
            {
                return;
            }

            Vector3 screenPosition = Mouse.current.position.ReadValue();
            Vector2 worldPosition = worldCamera.ScreenToWorldPoint(screenPosition);

            // 1. Get the current cell
            if (!grid.TryGetCellFromWorld(worldPosition, out GridCell cell))
            {
                ClearSelection();
                return;
            }

            // 2. Validate placement (occupancy)
            if (grid.IsOccupied(cell.Lane, cell.Column))
            {
                Debug.LogWarning("Cell Occupied");
                // Do nothing to the selection (keep the ghost active so player can choose another cell)
                return;
            }

            // 3. Validate placement (money check)
            if (moneyManager == null || !moneyManager.CanAfford(_selected.Cost))
            {
                Debug.LogWarning("Not Enough Money");
                // Do nothing to the selection
                return;
            }

            if (_selected.Prefab == null)
            {
                ClearSelection();
                return;
            }

            // 4. Spawn unit prefab using the CellToWorld wrapper
            Vector2 spawnPosition = grid.CellToWorld(cell);
            GameObject unitObject = Instantiate(_selected.Prefab, spawnPosition, Quaternion.identity);

            Unit unit = unitObject.GetComponent<Unit>();
            if (unit == null)
            {
                // Misconfigured prefab: clean up immediately to avoid stale state
                Destroy(unitObject);
                ClearSelection();
                return;
            }

            // Setup unit references
            unit.Setup(_selected, grid, cell.Lane, cell.Column);

            // 5. Register inside GridManager using PlaceUnit wrapper
            grid.PlaceUnit(cell, unitObject);

            // 6. Spend unit cost
            moneyManager.SpendMoney(_selected.Cost);

            // Log exactly as requested
            Debug.Log($"Placed {_selected.DisplayName} at ({cell.Lane},{cell.Column})");

            OnUnitPlaced?.Invoke(_selected);
            ClearSelection();
        }

        // --- Preview Ghost Management ---

        private void CreatePreview()
        {
            DestroyPreview();

            if (_selected == null)
            {
                return;
            }

            _previewInstance = new GameObject($"PlacementPreview_{_selected.DisplayName}");
            _previewRenderer = _previewInstance.AddComponent<SpriteRenderer>();
            
            // Draw ghost above tiles but below sorting layer details
            _previewRenderer.sortingOrder = 40;

            // Attempt to resolve sprite: use the data icon as the ghost sprite
            if (_selected.Icon != null)
            {
                _previewRenderer.sprite = _selected.Icon;
            }

            // Set initial alpha
            _previewRenderer.color = invalidColor;
        }

        private void UpdatePreview()
        {
            if (_previewInstance == null || grid == null || worldCamera == null)
            {
                return;
            }

            Vector3 screenPosition = Mouse.current.position.ReadValue();
            Vector2 worldPosition = worldCamera.ScreenToWorldPoint(screenPosition);

            if (grid.TryGetCellFromWorld(worldPosition, out GridCell cell))
            {
                // Snap ghost to nearest logical cell position
                _previewInstance.transform.position = grid.GetWorldPosition(cell.Lane, cell.Column);

                // Highlight validity
                bool canAfford = moneyManager != null && moneyManager.CanAfford(_selected.Cost);
                bool isOccupied = grid.IsOccupied(cell.Lane, cell.Column);

                if (canAfford && !isOccupied)
                {
                    _previewRenderer.color = validColor;
                }
                else
                {
                    _previewRenderer.color = invalidColor;
                }
            }
            else
            {
                // If cursor is outside the grid bounds, let preview follow mouse smoothly
                _previewInstance.transform.position = worldPosition;
                _previewRenderer.color = invalidColor;
            }
        }

        private void DestroyPreview()
        {
            if (_previewInstance != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_previewInstance);
                }
                else
                {
                    DestroyImmediate(_previewInstance);
                }
                _previewInstance = null;
                _previewRenderer = null;
            }
        }
    }
}