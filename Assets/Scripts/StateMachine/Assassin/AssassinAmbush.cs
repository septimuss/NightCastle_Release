using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static EnemySpecialMove;

public class AssassinAmbush : StateMachineBehaviour
{
    public float delayTime;
    private float timer;
    [Header("기습 낙하 세팅")]
    [SerializeField] private MoveType moveType = MoveType.Straight;
    [SerializeField] private AccelerationType accelerationType = AccelerationType.Constant;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private string nextAnimation; 
    private Vector2 targetPos;
    private FXManager effect;
    private EnemySpecialMove specialMove;
    private bool moveStarted = false;

    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (specialMove == null)
        {
            specialMove = animator.transform.parent.GetComponent<EnemySpecialMove>();
        }

        if (animator.TryGetComponent(out FXManager _effect))
        {
            effect = _effect;
        }
        timer = delayTime;
        targetPos = new Vector2(animator.transform.position.x, animator.transform.position.y - 5f);
        moveStarted = false;
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer <= 0f)
        {
            specialMove.StartMoveToPosition(targetPos, moveType, accelerationType, moveSpeed, true);
            timer = 10f;
        }
        else
        {
            timer -= Time.deltaTime;
        }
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
            moveStarted = false; // 중복 실행 방지
        }
    }

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        effect.CreateDust();
        specialMove.StopMove();
        moveStarted = false;
    }

    // OnStateMove is called right after Animator.OnAnimatorMove()
    //override public void OnStateMove(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that processes and affects root motion
    //}

    // OnStateIK is called right after Animator.OnAnimatorIK()
    //override public void OnStateIK(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that sets up animation IK (inverse kinematics)
    //}
}
