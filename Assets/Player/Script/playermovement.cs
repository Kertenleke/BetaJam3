using UnityEngine;
using UnityEngine.InputSystem;

public class playermovement : MonoBehaviour
{
    public float hiz = 10f;
    public LayerMask duvarLayer;

    private Vector3 tarPos;

    private void Start()
    {
        tarPos = transform.position;
    }

    private void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, tarPos, hiz * Time.deltaTime);

        if (Vector3.Distance(transform.position, tarPos) > 0.01f)
            return;
        
        Vector3 dir = Vector3.zero;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            dir = Vector3.up;
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            dir = Vector3.down;
        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            dir = Vector3.left;
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            dir = Vector3.right;

        if (dir != Vector3.zero)
        {
            Vector3 yeniHedef = tarPos + dir;

            if (!Physics2D.OverlapCircle(yeniHedef, 0.2f, duvarLayer))
                tarPos = yeniHedef;
        }
    }
}