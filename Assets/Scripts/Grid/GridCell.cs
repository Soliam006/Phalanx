using UnityEngine;


public readonly struct GridCell
{
    public GridCell(int lane, int column, Vector2 worldPosition)
    {
        Lane = lane;
        Column = column;
        WorldPosition = worldPosition;
    }

    public int Lane { get; }
    public int Column { get; }
    public Vector2 WorldPosition { get; }
}
