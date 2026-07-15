using UnityEngine;

public class GridManager : MonoBehaviour
{
    [SerializeField] private int rows = 5;

    [SerializeField] private int columns = 9;
    
    [SerializeField]
    private float cellSize = 1.6f;

    [SerializeField]
    private Transform gridOrigin;
}
