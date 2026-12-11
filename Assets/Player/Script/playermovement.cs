using UnityEngine;
using UnityEngine.InputSystem;

public class playermovement : MonoBehaviour
{
    public float hiz = 10f;
    public LayerMask duvarLayer;

    private Vector3 tarPos;
    [SerializeField] private Transform pSprite;
    [SerializeField] private BoxCollider2D col;
    public int kartopuScalecounter = 0;
    public int currentStage = 1;
    private const int minStage = 1;
    private const int maxStage = 3;
    [SerializeField] private float checkradius = 0.2f;
    private Vector3 checkOffset = Vector3.zero;
    private void Start()
    {
        tarPos = transform.position;
        ApplyStage(currentStage);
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

            if (!Physics2D.OverlapCircle(yeniHedef + checkOffset, checkradius, duvarLayer))
            {
                tarPos = yeniHedef;
                kartopuScalecounter++;
            }
        }
        if(Input.GetKeyDown(KeyCode.Space))
            ScaleUP();
        if(Input.GetKeyDown(KeyCode.R))
            ScaleDOWN();
    }
    private void ScaleUP()
    {
        if (currentStage >= maxStage)
            return;

        currentStage++;
        ApplyStage(currentStage);
    }

    private void ScaleDOWN()
    {
        if (currentStage <= minStage)
            return;

        currentStage--;
        ApplyStage(currentStage);
    }

    private void ApplyStage(int stage)
    {
        float size = stage;
        float offset = (stage - 1) * 0.5f;

        pSprite.localScale = new Vector3(size, size, 1f);
        pSprite.localPosition = new Vector3(offset, offset, 0f);

        checkOffset = new Vector3(offset, offset, 0f);

        if (stage == 1)
            checkradius = 0.2f;
        else if (stage == 2)
            checkradius = 0.9f;
        else if (stage == 3)
            checkradius = 1.4f;

        if (col != null)
        {
            col.size = new Vector2(size, size);
            col.offset = new Vector2(offset, offset);
        }
    }
}