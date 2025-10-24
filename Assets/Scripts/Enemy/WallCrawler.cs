using UnityEngine;

[RequireComponent(typeof(EnemyController))]
public class WallCrawler : MonoBehaviour
{
    public enum CrawlMode { Front, Ground }

    [Header("Mode")]
    [Tooltip("Select which probe triggers rotation logic (reverse flags always work regardless of this mode).")]
    public CrawlMode mode = CrawlMode.Front;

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
    public Transform groundRayOriginTransform;

    [Header("Control")]
    public bool isMoving = true;
    [Tooltip("When front ray hits, reverse direction instead of rotating.")]
    public bool frontHitReverse = false;
    [Tooltip("When ground/cliff check fails, reverse direction instead of rotating.")]
    public bool groundHitReverse = false;

    [Header("Rotation (defaults by spec)")]
    [Tooltip("Default turn when FRONT mode triggers.")]
    public float frontRotateAngle = 90f;     // spec: default 90
    [Tooltip("Default turn when GROUND mode triggers.")]
    public float groundRotateAngle = -90f;    // spec: default -90

    [Header("Debug")]
    public bool drawRays = true;

    private EnemyController enemyController;
    private float checkTimer = 0f;
    private float rotateTimer = 0f;
    private Vector2 moveDir;
    private bool rotateFlag = false;

    private void Awake()
    {
        enemyController = GetComponent<EnemyController>();
    }

    private void OnEnable()
    {
        // Move along the object's local +X in world space
        moveDir = transform.TransformDirection(Vector2.right);
    }

    public void StartCrawling() => isMoving = true;
    public void StopCrawling() => isMoving = false;

    public void ReverseDirection()
    {
        rotateFlag = !rotateFlag;
        moveDir = -moveDir;
        rotateTimer = rotateCooldown;
        SnapToTileGrid();
    }
    public void CleanUp()
    {
        rotateFlag = false;
    }

    private void FixedUpdate()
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

        if (!isMoving)
            return;

        Vector2 frontOrigin = frontRayOriginTransform != null
            ? (Vector2)frontRayOriginTransform.position
            : enemyController.body.position;

        Vector2 groundOrigin = groundRayOriginTransform != null
            ? (Vector2)groundRayOriginTransform.position
            : enemyController.body.position;

        Vector2 frontRayDir = moveDir;                 // forward along tangent
        Vector2 groundRayDir = -(Vector2)transform.up;  // toward current surface normal

        if (drawRays)
        {
            Debug.DrawRay(frontOrigin, frontRayDir * rayLength, Color.yellow);
            Debug.DrawRay(groundOrigin, groundRayDir * rayLength, Color.cyan);
        }

        // Probe both rays so reverse flags work regardless of selected rotation mode
        RaycastHit2D frontHit = Physics2D.Raycast(frontOrigin, frontRayDir, rayLength, groundLayer);
        RaycastHit2D groundHit = Physics2D.Raycast(groundOrigin, groundRayDir, rayLength, groundLayer);

        // Reverse checks (independent of rotation mode)
        if (frontHit.collider != null && frontHitReverse)
        {
            ReverseDirection();
            return;
        }
        if (groundHit.collider == null && groundHitReverse)
        {
            ReverseDirection();
            return;
        }

        // Rotation trigger based on selected mode
        if (mode == CrawlMode.Front)
        {
            if (frontHit.collider != null)
            {
                RotateSnap(frontRotateAngle); // default +90
                return;
            }
        }
        else // CrawlMode.Ground
        {
            if (groundHit.collider == null)
            {
                RotateSnap(groundRotateAngle); // default -90
                return;
            }
        }
    }

    /// <summary>
    /// ClosedRoom-style rotation: apply a relative turn, then snap to a cardinal
    /// orientation (0/90/180/-90) so transform.right matches the new moveDir.
    /// </summary>
    private void RotateSnap(float angle)
    {
        // 1) Virtually rotate the direction by the requested angle
        Vector2 turned = Quaternion.Euler(0f, 0f, angle) * moveDir;

        // 2) Snap to the dominant axis (cardinal)
        Vector2 snapped = Mathf.Abs(turned.x) > Mathf.Abs(turned.y)
            ? new Vector2(Mathf.Sign(turned.x), 0f)
            : new Vector2(0f, Mathf.Sign(turned.y));

        // 3) Map that cardinal to an absolute Z so transform.right == snapped
        float z = 0f;
        if (snapped.x > 0f) z = 0f;    // +X
        else if (snapped.x < 0f) z = 180f;  // -X
        else if (snapped.y > 0f) z = 90f;   // +Y
        else z = -90f;  // -Y

        transform.rotation = Quaternion.Euler(0f, 0f, z);

        // 4) Re-derive moveDir from the new local +X
        moveDir = (Vector2)transform.TransformDirection(Vector2.right);
        if (rotateFlag)
        {
            moveDir = -moveDir;
        }
        SnapToTileGrid();
        rotateTimer = rotateCooldown;
    }

    private void SnapToTileGrid()
    {
        Vector2 pos = enemyController.body.position;
        Vector2 dir = ((Vector2)transform.right).normalized;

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
