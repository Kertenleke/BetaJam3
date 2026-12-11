using System.Collections.Generic;
using UnityEngine;

public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    [Tooltip("Her bir grid karesinin dünya boyutu (varsayılan 1x1).")]
    public float cellSize = 1f;

    private readonly Dictionary<Vector2Int, List<GridObject>> grid = new();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public Vector3 GridToWorld(Vector2Int gridPos)
    {
        return new Vector3(gridPos.x * cellSize, gridPos.y * cellSize, 0f);
    }

    public Vector2Int WorldToGrid(Vector3 worldPos)
    {
        return new Vector2Int(
            Mathf.RoundToInt(worldPos.x / cellSize),
            Mathf.RoundToInt(worldPos.y / cellSize)
        );
    }

    public void Register(GridObject obj)
    {
        if (!grid.TryGetValue(obj.gridPos, out var list))
        {
            list = new List<GridObject>();
            grid[obj.gridPos] = list;
        }

        if (!list.Contains(obj))
            list.Add(obj);
    }

    public void Unregister(GridObject obj)
    {
        if (grid.TryGetValue(obj.gridPos, out var list))
            list.Remove(obj);
    }

    public bool IsBlocked(Vector2Int pos)
    {
        if (!grid.TryGetValue(pos, out var list))
            return false;

        foreach (var obj in list)
        {
            if (obj.isSolid)
                return true;
        }

        return false;
    }

    public void MoveObject(GridObject obj, Vector2Int targetPos)
    {
        Unregister(obj);
        obj.gridPos = targetPos;
        Register(obj);
    }
}
