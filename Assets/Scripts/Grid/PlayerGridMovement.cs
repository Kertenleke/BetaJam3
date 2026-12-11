using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(GridObject))]
public class PlayerGridMovement : MonoBehaviour
{
    [Tooltip("Bir kareden diğerine kayma süresi (saniye).")]
    public float moveDuration = 0.12f;

    [Tooltip("Tuşa basılı tutunca bir sonraki adım için bekleme süresi.")]
    public float repeatDelay = 0.04f;

    private GridObject gridObj;
    private bool isMoving;
    private float nextMoveTime;

    private void Awake()
    {
        gridObj = GetComponent<GridObject>();
    }

    private void Update()
    {
        if (isMoving || Time.time < nextMoveTime)
            return;

        Vector2Int dir = ReadDirectionInput();
        if (dir != Vector2Int.zero)
            TryMove(dir);
    }

    private Vector2Int ReadDirectionInput()
    {
        var kb = Keyboard.current;
        if (kb == null) return Vector2Int.zero;

        // Sadece tek eksende (4 yönlü) hareket: çapraz yürümeyi engeller
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) return Vector2Int.up;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) return Vector2Int.down;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) return Vector2Int.left;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) return Vector2Int.right;

        return Vector2Int.zero;
    }

    private void TryMove(Vector2Int dir)
    {
        if (GridManager.Instance == null) return;

        Vector2Int targetPos = gridObj.gridPos + dir;

        // Hedef karede engel varsa hareket etme
        if (GridManager.Instance.IsBlocked(targetPos))
            return;

        // Mantıksal konumu güncelle, sonra görseli kaydır
        GridManager.Instance.MoveObject(gridObj, targetPos);
        Vector3 targetWorldPos = GridManager.Instance.GridToWorld(targetPos);
        StartCoroutine(SmoothMove(targetWorldPos));
    }

    private IEnumerator SmoothMove(Vector3 targetWorldPos)
    {
        isMoving = true;
        Vector3 startPos = transform.position;
        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / moveDuration);
            transform.position = Vector3.Lerp(startPos, targetWorldPos, t);
            yield return null;
        }

        transform.position = targetWorldPos;
        isMoving = false;
        nextMoveTime = Time.time + repeatDelay;
    }
}
