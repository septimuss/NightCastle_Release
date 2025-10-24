using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GroundCheck : MonoBehaviour
{

    [SerializeField] private Vector2 boxSize;
    [SerializeField] private float castDistance;
    [SerializeField] private float slopeDistance;
    [SerializeField] private float slopeXoffset;
    [SerializeField] private float slopeYoffset;

    public bool grounded;
    public bool isSlope;

    private Rigidbody2D ridBody;
    private float angle;
    [HideInInspector] public Vector2 per;
    private LayerMask mask;

    private void Awake()
    {
        if(TryGetComponent(out Rigidbody2D _ridBody))
        {
            ridBody = _ridBody;
        }
    }

    public void GroundChecking()
    {
        mask = LayerMask.GetMask("Ground");
        RaycastHit2D raycastHit = Physics2D.BoxCast(transform.position, boxSize, 0f, -transform.up, castDistance, mask);
        if (raycastHit.collider != null)
        {
            if (raycastHit.collider.CompareTag("Ground"))
            {
                grounded = true;
                return;
            }
            else if (raycastHit.collider.CompareTag("Platform"))
            {
                if(gameObject.CompareTag("PlayerBody"))
                {
                    if (ridBody.linearVelocity.y <= 0.1f && ridBody.linearVelocity.y >= -0.1f)
                    {
                        grounded = true;
                    }
                    else
                    {
                        grounded = false;
                    }
                }
                else
                {
                    grounded = true;
                }
            }
            else
            {
                grounded = false;
            }
        }
        else
        {
            grounded = false;
        }
    }
    public void Slope()
    {
        // 좌우 Raycast 포지션 계산
        Vector2 rightRayPosition = new Vector2(transform.position.x + slopeXoffset, transform.position.y + slopeYoffset);
        Vector2 leftRayPosition = new Vector2(transform.position.x - slopeXoffset, transform.position.y + slopeYoffset);

        // 좌우 Raycast 실행
        RaycastHit2D rightHit = Physics2D.Raycast(rightRayPosition, Vector2.down, slopeDistance, mask);
        RaycastHit2D leftHit = Physics2D.Raycast(leftRayPosition, Vector2.down, slopeDistance, mask);

        // 우측 경사면 체크
        bool isRightSlope = CheckSlopeFromHit(rightHit);
        // 좌측 경사면 체크
        bool isLeftSlope = CheckSlopeFromHit(leftHit);
        // 최종 경사면 상태 결정
        isSlope = isRightSlope || isLeftSlope;

        // 디버그 라인 그리기
        DrawSlopeDebugLines(rightRayPosition, leftRayPosition);
    }

    private bool CheckSlopeFromHit(RaycastHit2D hit)
    {
        if (hit.collider == null)
            return false;

        angle = Vector2.Angle(hit.normal, Vector2.up);

        // 각도가 0이 아닐 때만 per 업데이트 (수직/수평 제외)
        if (angle != 0)
        {
            per = Vector2.Perpendicular(hit.normal).normalized;
        }

        // 디버그 라인: 법선벡터(파란색), 수직벡터(빨간색)
        Debug.DrawLine(hit.point, hit.point + hit.normal, Color.blue);
        Debug.DrawLine(hit.point, hit.point + per, Color.red);

        return angle != 0;
    }

    private void DrawSlopeDebugLines(Vector2 rightRayPos, Vector2 leftRayPos)
    {
        // slopeDistance를 반영한 Raycast 디버그 라인 (초록색)
        Debug.DrawLine(rightRayPos, rightRayPos + Vector2.down * slopeDistance, Color.green);
        Debug.DrawLine(leftRayPos, leftRayPos + Vector2.down * slopeDistance, Color.green);
    }
    private void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(transform.position - transform.up * castDistance, boxSize);
    }
}