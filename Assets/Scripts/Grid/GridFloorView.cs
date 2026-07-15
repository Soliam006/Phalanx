using System.Collections.Generic;
using UnityEngine;

namespace SpartaDefense.Grid
{
    /// <summary>
    /// Presentation layer for the grid. Reads the logical layout from <see cref="GridManager"/>
    /// and spawns one visible floor slot per cell so the player can see where units may stand.
    /// Kept separate from <see cref="GridManager"/> to preserve logic/presentation separation.
    /// </summary>
    [RequireComponent(typeof(GridManager))]
    public sealed class GridFloorView : MonoBehaviour
    {
        [SerializeField] private GridManager grid;
        [Tooltip("Optional floor tile sprite. A neutral placeholder is generated when left empty.")]
        [SerializeField] private Sprite slotSprite;
        [SerializeField] private Color colorA = new Color(0.32f, 0.42f, 0.20f, 0.55f);
        [SerializeField] private Color colorB = new Color(0.26f, 0.36f, 0.16f, 0.55f);
        [Tooltip("Fraction of the cell size the tile occupies (leaves a gap between slots).")]
        [SerializeField, Range(0.1f, 1f)] private float fill = 0.95f;
        [SerializeField] private int sortingOrder = -100;

        private readonly List<GameObject> _slots = new List<GameObject>();
        private Sprite _generatedSprite;

        private void Awake()
        {
            if (grid == null)
            {
                grid = GetComponent<GridManager>();
            }
        }

        private void Start()
        {
            Build();
        }

        /// <summary>Rebuilds every floor slot from the current grid configuration.</summary>
        public void Build()
        {
            Clear();

            Sprite sprite = slotSprite != null ? slotSprite : GetOrCreatePlaceholderSprite();
            float spriteUnits = sprite.bounds.size.x <= 0f ? 1f : sprite.bounds.size.x;
            float scale = grid.CellSize * fill / spriteUnits;

            var root = new GameObject("FloorSlots").transform;
            root.SetParent(transform, false);

            for (int lane = 0; lane < grid.Rows; lane++)
            {
                for (int column = 0; column < grid.Columns; column++)
                {
                    var slot = new GameObject($"Slot_{lane}_{column}");
                    slot.transform.SetParent(root, false);
                    slot.transform.position = grid.GetWorldPosition(lane, column);
                    slot.transform.localScale = Vector3.one * scale;

                    var renderer = slot.AddComponent<SpriteRenderer>();
                    renderer.sprite = sprite;
                    renderer.color = (lane + column) % 2 == 0 ? colorA : colorB;
                    renderer.sortingOrder = sortingOrder;

                    _slots.Add(slot);
                }
            }
        }

        /// <summary>Destroys all previously spawned slots.</summary>
        public void Clear()
        {
            foreach (GameObject slot in _slots)
            {
                if (slot != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(slot);
                    }
                    else
                    {
                        DestroyImmediate(slot);
                    }
                }
            }

            _slots.Clear();

            Transform existing = transform.Find("FloorSlots");
            if (existing != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(existing.gameObject);
                }
                else
                {
                    DestroyImmediate(existing.gameObject);
                }
            }
        }

        /// <summary>Lazily builds a 1x1 world-unit white sprite used when no slot sprite is assigned.</summary>
        private Sprite GetOrCreatePlaceholderSprite()
        {
            if (_generatedSprite != null)
            {
                return _generatedSprite;
            }

            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }
            texture.SetPixels(pixels);
            texture.Apply();

            _generatedSprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return _generatedSprite;
        }
    }
}