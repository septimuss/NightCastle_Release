using UnityEngine;

public class BehaviourCrossEntry : StateMachineBehaviour
{
    private StatsManager stats;
    private EnemySpecialMove specialMove;
    [SerializeField] private bool moveRight;
    [SerializeField] private bool moveLeft;
    [SerializeField] private float moveLength = 5f;
    private Vector2 rightPos;
    private Vector2 leftPos;
    private bool moveStarted = false;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator.transform.parent.TryGetComponent(out StatsManager _stats))
        {
            stats = _stats;
        }
        if (animator.transform.parent.TryGetComponent(out EnemySpecialMove _enemySpecialMove))
        {
            specialMove = _enemySpecialMove;
        }
        if (stats != null)
        {
            stats.IgnoreDamageSwitch(true);
        }
        moveStarted = false;
        rightPos = new Vector2(stats.transform.position.x + moveLength, stats.transform.position.y);
        leftPos = new Vector2(stats.transform.position.x - moveLength, stats.transform.position.y);
        if (moveRight)
        {
            specialMove.StartMoveToPosition(rightPos);
        }
        else
        {
            specialMove.StartMoveToPosition(leftPos);
        }
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (specialMove.IsMoving)
        {
            moveStarted = true;
        }
        else if (moveStarted) // 이동이 시작되었다가 끝난 경우에만{
        {
            animator.SetTrigger("idle");
            moveStarted = false; // 중복 실행 방지
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        stats.IgnoreDamageSwitch(false);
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
