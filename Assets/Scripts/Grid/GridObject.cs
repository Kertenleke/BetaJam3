using UnityEngine;

public class GridObject : MonoBehaviour
{
    public Vector2Int gridPos;

    [Tooltip("Duvar gibi içinden geçilemeyen bir obje mi?")]
    public bool isSolid;

    private void Start()
    {
        if (GridManager.Instance == null)
        {
            Debug.LogError("Sahnede GridManager yok! Lütfen boş bir objeye GridManager scriptini ekle.");
            return;
        }

        // Başlangıçta objeyi en yakın grid karesine oturt
        gridPos = GridManager.Instance.WorldToGrid(transform.position);
        transform.position = GridManager.Instance.GridToWorld(gridPos);

        GridManager.Instance.Register(this);
    }

    private void OnDestroy()
    {
        if (GridManager.Instance != null)
            GridManager.Instance.Unregister(this);
    }
}
