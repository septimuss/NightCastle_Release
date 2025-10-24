using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using static EnemySpecialMove;

public class EligosJump : StateMachineBehaviour
{
    [Header("먼 곳으로 점프")]
    [SerializeField] private bool farAction;
    [SerializeField] private string farTrigger = "";

    [Header("중앙으로 점프")]
    [SerializeField] private bool centerAction;
    [SerializeField] private string centerTrigger = "";
    [SerializeField] private Vector2 center;
    [SerializeField] private Vector2 offsetX;
    [SerializeField] private Vector2 offsetY;

    [Header("EnemySpecialMove 세팅")]
    [SerializeField] private MoveType moveType = MoveType.Straight;
    [SerializeField] private AccelerationType accelerationType = AccelerationType.Constant;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private bool stopOnGround = false; // 그라운드 검출시 정지
    [SerializeField] private float arcHeight = 3f; // 포물선 높이

    private EnemySpecialMove specialMove;
    private FXManager effect;
    private Vector2 targetPos;
    private bool moveStarted = false;

    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (specialMove == null)
        {
            animator.transform.parent.TryGetComponent(out specialMove);
        }
        if (effect == null && animator.TryGetComponent(out FXManager _effect))
        {
            effect = _effect;
        }
        if (farAction)
        {        
            targetPos = VectorUtils.GetFurthest(animator.transform.parent.position, center, center + offsetX, center - offsetX);
        }
        else
        {
            targetPos = center;
        }
        specialMove.StartMoveToPosition(targetPos, moveType, accelerationType, moveSpeed, stopOnGround, arcHeight, false, false);
        effect.DashFX(true, animator.transform.parent.localScale.x);
        effect.CreateDust();
        moveStarted = false;
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        // 이동이 시작되었고, 이제 끝났을 때만 트리거
        if (specialMove.IsMoving)
        {
            moveStarted = true;
        }
        else if (moveStarted) // 이동이 시작되었다가 끝난 경우에만
        {
            moveStarted = false; // 중복 실행 방지
            if (farAction)
            {
                animator.SetTrigger(farTrigger);
            }
            else
            {
                animator.SetTrigger(centerTrigger);
            }
        }
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        effect.DashFX(false, 0f);
    }
}
