using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SurfaceWalker : MonoBehaviour
{
    [Header("이동 설정")]
    public float moveSpeed = 2f;

    [Header("표면 감지 설정")]
    public float rayDistance = 0.6f;
    public LayerMask groundLayerMask = -1;

    [Header("디버그")]
    public bool showDebugRays = true;

    // 4방향 정의 (시계방향)
    public enum Direction { Down = 0, Right = 1, Up = 2, Left = 3 }
    private Direction currentDirection = Direction.Right;

    // 방향별 벡터
    private Vector2[] directionVectors = { Vector2.down, Vector2.right, Vector2.up, Vector2.left };
    private float[] directionAngles = { 0f, 90f, 180f, 270f };

    private Collider2D col;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
    }

    private void Update()
    {
        MoveAlongSurface();
    }

    private bool hasDirectionChanged = false; // 방향 전환 플래그

    private void MoveAlongSurface()
    {
        // 방향이 바뀐 직후에는 한 프레임 대기
        if (hasDirectionChanged)
        {
            hasDirectionChanged = false;
            UpdateRotation();
            return;
        }

        // 1. 현재 방향으로 이동 시도
        if (CanMoveInCurrentDirection())
        {
            // 이동 (월드 좌표 기준)
            Vector2 movement = directionVectors[(int)currentDirection] * moveSpeed * Time.deltaTime;
            transform.position += (Vector3)movement;
        }
        else
        {
            // 2. 막혔으면 다음 표면 찾기 (우측 우선 규칙)
            FindNextSurface();
            hasDirectionChanged = true; // 방향 전환 플래그 설정
        }

        // 3. 항상 현재 방향에 맞게 회전 유지
        UpdateRotation();
    }

    private bool CanMoveInCurrentDirection()
    {
        // 현재 방향의 접촉면에서 앞으로 한 스텝 이동했을 때 바닥이 있는지 체크
        Vector2 contactEdge = GetContactEdgePosition(currentDirection);
        Vector2 moveDir = directionVectors[(int)currentDirection]; // 월드 좌표 기준
        Vector2 futureContactPos = contactEdge + moveDir * (rayDistance * 0.5f);

        // 미래 위치에서 현재와 같은 방향으로 표면이 있는지 체크
        Vector2 surfaceCheckDir = GetSurfaceCheckDirection(currentDirection);
        RaycastHit2D hit = Physics2D.Raycast(futureContactPos, surfaceCheckDir, rayDistance, groundLayerMask);

        return hit.collider != null;
    }

    private void FindNextSurface()
    {
        // 우측 우선 규칙: 오른쪽 -> 직진 -> 왼쪽 -> 뒤 순서로 체크
        Direction[] checkOrder = GetDirectionCheckOrder();

        foreach (Direction dir in checkOrder)
        {
            if (HasSurfaceInDirection(dir))
            {
                Direction oldDirection = currentDirection;
                currentDirection = dir;
                AttachToSurface(dir);

                // 방향 전환 후 실제로 이동 가능한지 재확인
                if (CanMoveInCurrentDirection())
                {
                    Debug.Log($"새로운 방향으로 전환 성공: {oldDirection} -> {dir}");
                    return;
                }
                else
                {
                    Debug.Log($"방향 {dir} 전환했지만 이동 불가 - 다음 방향 시도");
                    // 이동 불가하면 원래 방향으로 되돌리고 다음 방향 시도
                    currentDirection = oldDirection;
                    continue;
                }
            }
        }

        Debug.LogWarning("이동할 수 있는 방향이 없습니다! 제자리에서 대기");
        // 모든 방향이 막혔으면 제자리에서 대기 (무한 루프 방지)
    }

    private Direction[] GetDirectionCheckOrder()
    {
        // 현재 방향 기준 우측 우선 순서
        int current = (int)currentDirection;
        return new Direction[]
        {
            (Direction)((current + 1) % 4), // 오른쪽 (시계방향)
            (Direction)current,              // 직진  
            (Direction)((current + 3) % 4), // 왼쪽 (반시계방향)
            (Direction)((current + 2) % 4)  // 뒤 (180도)
        };
    }

    private bool HasSurfaceInDirection(Direction dir)
    {
        // 해당 방향의 접촉면에서 표면 체크
        Vector2 contactEdge = GetContactEdgePosition(dir);
        Vector2 checkDir = directionVectors[(int)dir];
        RaycastHit2D hit = Physics2D.Raycast(contactEdge, checkDir, rayDistance, groundLayerMask);

        return hit.collider != null;
    }

    private void AttachToSurface(Direction dir)
    {
        // 해당 방향으로 표면 찾기
        Vector2 contactEdge = GetContactEdgePosition(dir);
        Vector2 checkDir = directionVectors[(int)dir];
        RaycastHit2D hit = Physics2D.Raycast(contactEdge, checkDir, rayDistance, groundLayerMask);

        if (hit.collider != null)
        {
            // 오브젝트의 접촉면이 표면에 딱 붙도록 위치 계산
            Vector2 newPosition = CalculateAttachPosition(hit.point, hit.normal, dir);
            transform.position = newPosition;
        }
    }

    private Vector2 CalculateAttachPosition(Vector2 surfacePoint, Vector2 surfaceNormal, Direction attachDirection)
    {
        Vector2 colliderSize = GetColliderSize();
        Vector2 offset = Vector2.zero;

        // 각 방향별로 오브젝트 중심이 어디에 위치해야 접촉면이 표면에 붙는지 계산
        switch (attachDirection)
        {
            case Direction.Down:   // 아래쪽 표면에 붙을 때 (오브젝트가 표면 위에)
                offset = Vector2.up * (colliderSize.y * 0.5f);
                break;

            case Direction.Right:  // 오른쪽 표면에 붙을 때 (오브젝트가 표면 왼쪽에)
                offset = Vector2.left * (colliderSize.x * 0.5f);
                break;

            case Direction.Up:     // 위쪽 표면에 붙을 때 (오브젝트가 표면 아래에)
                offset = Vector2.down * (colliderSize.y * 0.5f);
                break;

            case Direction.Left:   // 왼쪽 표면에 붙을 때 (오브젝트가 표면 오른쪽에)
                offset = Vector2.right * (colliderSize.x * 0.5f);
                break;
        }

        // 표면 지점에서 약간 떨어뜨려서 + 오브젝트 중심 오프셋
        return surfacePoint + surfaceNormal * 0.01f + offset;
    }

    private Vector2 GetContactEdgePosition(Direction dir)
    {
        Vector2 colliderSize = GetColliderSize();
        Vector2 currentPos = transform.position;

        // 각 방향의 접촉면(가장자리) 위치 계산
        switch (dir)
        {
            case Direction.Down:
                return currentPos + Vector2.down * (colliderSize.y * 0.5f);
            case Direction.Right:
                return currentPos + Vector2.right * (colliderSize.x * 0.5f);
            case Direction.Up:
                return currentPos + Vector2.up * (colliderSize.y * 0.5f);
            case Direction.Left:
                return currentPos + Vector2.left * (colliderSize.x * 0.5f);
            default:
                return currentPos;
        }
    }

    private Vector2 GetSurfaceCheckDirection(Direction moveDir)
    {
        // 이동 방향에 따라 붙어야 할 표면 찾는 방향
        switch (moveDir)
        {
            case Direction.Down: return Vector2.left;  // 아래로 이동 = 왼쪽 벽에 붙음
            case Direction.Right: return Vector2.down;  // 오른쪽 이동 = 아래 바닥에 붙음  
            case Direction.Up: return Vector2.right; // 위로 이동 = 오른쪽 벽에 붙음
            case Direction.Left: return Vector2.down;  // 왼쪽 이동 = 아래 바닥에 붙음
            default: return Vector2.down;
        }
    }

    private Vector2 GetColliderSize()
    {
        if (col == null) return Vector2.one * 0.5f;

        if (col is BoxCollider2D box)
            return box.size;
        else if (col is CircleCollider2D circle)
            return Vector2.one * (circle.radius * 2f);
        else if (col is CapsuleCollider2D capsule)
            return capsule.size;

        return Vector2.one * 0.5f;
    }

    private Vector2 GetCurrentDirectionVector()
    {
        return directionVectors[(int)currentDirection];
    }

    private void UpdateRotation()
    {
        float targetAngle = directionAngles[(int)currentDirection];
        transform.rotation = Quaternion.Euler(0, 0, targetAngle);
    }

    // 외부에서 초기 방향 설정
    public void SetInitialDirection(Direction dir)
    {
        currentDirection = dir;
        UpdateRotation();
    }

    private void OnDrawGizmos()
    {
        if (!showDebugRays || col == null) return;

        // 현재 이동 방향의 접촉면에서 레이 (월드 좌표 기준)
        Gizmos.color = Color.green;
        Vector2 contactEdge = GetContactEdgePosition(currentDirection);
        Vector2 moveDir = directionVectors[(int)currentDirection]; // 월드 좌표 기준
        Gizmos.DrawRay(contactEdge, moveDir * rayDistance);
        Gizmos.DrawWireSphere(contactEdge, 0.05f);

        // 4방향 접촉면 표시
        Gizmos.color = Color.yellow;
        for (int i = 0; i < 4; i++)
        {
            Vector2 edgePos = GetContactEdgePosition((Direction)i);
            Gizmos.DrawWireSphere(edgePos, 0.03f);
        }

        // 미래 위치에서의 표면 체크
        if (Application.isPlaying)
        {
            Vector2 futureContactPos = contactEdge + moveDir * (rayDistance * 0.5f);
            Vector2 surfaceCheckDir = GetSurfaceCheckDirection(currentDirection);

            Gizmos.color = Color.blue;
            Gizmos.DrawRay(futureContactPos, surfaceCheckDir * rayDistance);
            Gizmos.DrawWireSphere(futureContactPos, 0.04f);
        }
    }
}