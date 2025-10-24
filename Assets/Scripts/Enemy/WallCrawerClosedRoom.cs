using UnityEngine;
using UnityEngine.UIElements;

public class WallCrawerClosedRoom : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 2f;

    [Header("Ray Settings")]
    public float rayLength = 0.1f;
    public LayerMask groundLayer;
    [Header("Timing")]
    public float checkInterval = 0.05f;
    public float rotateCooldown = 0.15f;
    [Header("Ray Origin Nodes")]
    public Transform frontRayOriginTransform;
    [Header("Control")]
    public bool isMoving = true;

    private EnemyController enemyController;
    private float checkTimer = 0f;
    private float rotateTimer = 0f;
    private Vector2 moveDir;
    private bool rotate = false;

    private void Awake()
    {
        TryGetComponent(out enemyController);
    }
    void OnEnable()
    {
        CleanUp();
        moveDir = transform.TransformDirection(Vector2.right);
    }
    public void StartCrawling()
    {
        isMoving = true;
    }
    public void StopCrawling()
    {
        isMoving = false;
    }
    public void CleanUp()
    {
        rotate = false;
    }
    public void ReverseDirection()
    {
        moveDir = -moveDir;
        rotate = !rotate;
        rotateTimer = rotateCooldown;
    }
    void FixedUpdate()
    {
        checkTimer += Time.fixedDeltaTime;
        rotateTimer -= Time.fixedDeltaTime;

        if (isMoving)
        {
            enemyController.body.MovePosition(enemyController.body.position + moveDir * moveSpeed * Time.fixedDeltaTime);
        }
        if (checkTimer < checkInterval || rotateTimer > 0f)
            return;
        checkTimer = 0f;

        // 이동이 비활성화된 경우 충돌 검사도 중단
        if (!isMoving)
            return;

        Vector2 frontOrigin = frontRayOriginTransform != null
     ? (Vector2)frontRayOriginTransform.position
     : enemyController.body.position;
        Vector2 frontRayDir = moveDir;
        Debug.DrawRay(frontOrigin, frontRayDir * rayLength, Color.red);
        // Wall check
        RaycastHit2D frontHit = Physics2D.Raycast(frontOrigin, frontRayDir, rayLength, groundLayer);
        if (frontHit.collider != null)
        {
            RotateByAngle();
            return;
        }
        void RotateByAngle()
        {
            // moveDir에 따라 고정 Z각도로만 회전
            Vector2 d = moveDir;
            // 부동소수 오차 대비: 더 큰 축으로 카디널 스냅
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) d = new Vector2(Mathf.Sign(d.x), 0f);
            else d = new Vector2(0f, Mathf.Sign(d.y));
            float z =
            (d.x > 0f) ? 90f :
            (d.x < 0f) ? -90f :
            (d.y > 0f) ? 180f : 0f;  // (0,-1) 포함
            transform.rotation = Quaternion.Euler(0f, 0f, z);
            moveDir = transform.TransformDirection(Vector2.right);
            if(rotate)
            {
                moveDir = -moveDir;
            }
            SnapToTileGrid();
            rotateTimer = rotateCooldown;
        }
        void SnapToTileGrid()
        {
            Vector2 pos = enemyController.body.position;
            Vector2 dir = transform.right.normalized;

            if (Mathf.Abs(Vector2.Dot(dir, Vector2.right)) > 0.9f)
            {
                pos.y = Mathf.Round(pos.y);
            }
            else if (Mathf.Abs(Vector2.Dot(dir, Vector2.up)) > 0.9f)
            {
                pos.x = Mathf.Round(pos.x);
            }

            enemyController.body.position = pos;
            transform.position = pos;
        }
    }
}
