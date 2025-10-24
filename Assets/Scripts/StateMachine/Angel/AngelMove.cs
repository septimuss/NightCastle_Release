using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static EnemySpecialMove;

public class AngelMove : StateMachineBehaviour
{
    [Header("기준 좌표")]
    [SerializeField] private Vector2 right;
    [SerializeField] private Vector2 left;
    [SerializeField] private Vector2 center;
    [Header("EnemySpecialMove 세팅")]
    [SerializeField] private MoveType moveType = MoveType.Straight;
    [SerializeField] private AccelerationType accelerationType = AccelerationType.Constant;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private bool stopOnGround = false; // 그라운드 검출시 정지
    [SerializeField] private float maxArcHeight = 3f; // 포물선 높이 최대값
    [SerializeField] private float minArcHeight = -3f; // 포물선 높이 최소값
    [SerializeField] private string nextAnimation = ""; // 다음 애니메이션 트리거 이름
    private FXManager effect;
    private EnemySpecialMove specialMove;
    private Transform playerPos;
    private bool moveStarted = false;
    private int rand;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (specialMove == null)
        {
            animator.transform.parent.TryGetComponent(out specialMove);
        }
        if (specialMove.enemyController.sightCheck.target != null)
        {
            playerPos = specialMove.enemyController.sightCheck.target.transform;
        }
        else
        {
            playerPos = GameObject.FindGameObjectWithTag("PlayerBody").GetComponent<Transform>();
        }
        if (effect == null && animator.TryGetComponent(out FXManager _effect))
        {
            effect = _effect;
        }
        effect.DashFX(true, animator.transform.parent.localScale.x);
        Vector2 playerClosest = VectorUtils.GetClosest(playerPos.position, right, center, left);
        Vector2 angelClosest = VectorUtils.GetClosest(animator.transform.position, left, center, right);

        if (playerClosest == right || playerClosest == left)
        {
            if (angelClosest != center)
            {
                float randomHeight = Random.Range(minArcHeight, maxArcHeight);
                specialMove.StartMoveToPosition(center, moveType, accelerationType, moveSpeed, stopOnGround, randomHeight, false, false);
            }
            else
            {
                Vector2 playerFurthest = VectorUtils.GetFurthest(playerPos.position, right, center, left);
                float randomHeight = Random.Range(minArcHeight, maxArcHeight);
                specialMove.StartMoveToPosition(playerFurthest, moveType, accelerationType, moveSpeed, stopOnGround, randomHeight, false, false);
            }
        }
        else
        {
            Vector2 playerFurthest = VectorUtils.GetFurthest(playerPos.position, right, center, left);
            float randomHeight = Random.Range(minArcHeight, maxArcHeight);
            specialMove.StartMoveToPosition(playerFurthest, moveType, accelerationType, moveSpeed, stopOnGround, randomHeight, false, false);
        }
        moveStarted = false;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        // 이동이 시작되었고, 이제 끝났을 때만 트리거
        if (specialMove.IsMoving)
        {
            moveStarted = true;
        }
        else if (moveStarted) // 이동이 시작되었다가 끝난 경우에만
        {
            if (nextAnimation != "")
            {
                animator.SetTrigger(nextAnimation);
            }
            else
            {
                animator.SetTrigger("idle");
            }
                moveStarted = false; // 중복 실행 방지
        }
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        effect.DashFX(false, animator.transform.parent.localScale.x);
        specialMove.enemyController.TrackingTarget(playerPos);
        specialMove.StopMove();
        moveStarted = false;
    }
}

