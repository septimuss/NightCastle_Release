using UnityEngine;
using UnityEngine.Rendering;
using static EnemySpecialMove;

public class AngelEvade : StateMachineBehaviour
{
    [Header("회피 기동용 기준 좌표")]
    [SerializeField] private float centerY = 28f;
    [SerializeField] private float baseX = 4f;
    [SerializeField] private float baseY = 2f;

    [Header("EnemySpecialMove 세팅")]
    [SerializeField] private MoveType moveType = MoveType.Straight;
    [SerializeField] private AccelerationType accelerationType = AccelerationType.Constant;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private bool stopOnGround = false; // 그라운드 검출시 정지
    [SerializeField] private float maxArcHeight = 3f; // 포물선 높이 최대값
    [SerializeField] private float minArcHeight = -3f; // 포물선 높이 최소값
    [SerializeField] private bool useRandom = true; // 행동에서 랜덤을 사용할지말지 결정.
    [SerializeField] private string rand0Trigger = ""; // 다음 애니메이션 트리거 이름
    [SerializeField] private string rand1Trigger = ""; // 다음 애니메이션 트리거 이름
    [SerializeField] private string nextTrigger = ""; // 다음 애니메이션 트리거 이름
    private EnemySpecialMove specialMove;
    private Transform playerPos;
    private Vector2 targetPos;
    private float arcHeight;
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
        specialMove.enemyController.TrackingTarget(playerPos);
        arcHeight = Random.Range(minArcHeight, maxArcHeight);
        if (animator.transform.parent.position.y < centerY)
        {
            rand = Random.Range(0, 2);
            if (rand == 0) // 목표 : up
            {
                rand = Random.Range(0, 2);
                if (rand == 0)
                {
                    float newX = baseX * -1f;
                    float newY = baseY * 2f;
                    targetPos = new Vector2(animator.transform.parent.position.x + newX, animator.transform.parent.position.y + newY);
                }
                else
                {
                    float newX = baseX * 1f;
                    float newY = baseY * 2f;
                    targetPos = new Vector2(animator.transform.parent.position.x + newX, animator.transform.parent.position.y + newY);
                }
                specialMove.StartMoveToPosition(targetPos, moveType, accelerationType, moveSpeed, stopOnGround, arcHeight, false, false);
            }
            else // 목표 : center
            {
                rand = Random.Range(0, 2);
                if (rand == 0)
                {
                    float newX = baseX * -1f;
                    float newY = baseY * 1f;
                    targetPos = new Vector2(animator.transform.parent.position.x + newX, animator.transform.parent.position.y + newY);
                }
                else
                {
                    float newX = baseX * 1f;
                    float newY = baseY * 1f;
                    targetPos = new Vector2(animator.transform.parent.position.x + newX, animator.transform.parent.position.y + newY);
                }
                specialMove.StartMoveToPosition(targetPos, moveType, accelerationType, moveSpeed, stopOnGround, arcHeight, false, false);
            }
        }
        else if (animator.transform.parent.position.y > centerY)
        {
            rand = Random.Range(0, 2);
            if (rand == 0) // 목표 : down
            {
                rand = Random.Range(0, 2);
                if (rand == 0)
                {
                    float newX = baseX * -1f;
                    float newY = baseY * -2f;
                    targetPos = new Vector2(animator.transform.parent.position.x + newX, animator.transform.parent.position.y + newY);
                }
                else
                {
                    float newX = baseX * 1f;
                    float newY = baseY * -2f;
                    targetPos = new Vector2(animator.transform.parent.position.x + newX, animator.transform.parent.position.y + newY);
                }
                specialMove.StartMoveToPosition(targetPos, moveType, accelerationType, moveSpeed, stopOnGround, arcHeight, false, false);
            }
            else // 목표 : center
            {
                rand = Random.Range(0, 2);
                if (rand == 0)
                {
                    float newX = baseX * -1f;
                    float newY = baseY * -1f;
                    targetPos = new Vector2(animator.transform.parent.position.x + newX, animator.transform.parent.position.y + newY);
                }
                else
                {
                    float newX = baseX * 1f;
                    float newY = baseY * -1f;
                    targetPos = new Vector2(animator.transform.parent.position.x + newX, animator.transform.parent.position.y + newY);
                }
                specialMove.StartMoveToPosition(targetPos, moveType, accelerationType, moveSpeed, stopOnGround, arcHeight, false, false);
            }
        }
        else
        {
            rand = Random.Range(0, 2);
            if (rand == 0) // 목표 : up
            {
                rand = Random.Range(0, 2);
                if (rand == 0)
                {
                    float newX = baseX * -1f;
                    float newY = baseY * 1f;
                    targetPos = new Vector2(animator.transform.parent.position.x + newX, animator.transform.parent.position.y + newY);
                }
                else
                {
                    float newX = baseX * 1f;
                    float newY = baseY * 1f;
                    targetPos = new Vector2(animator.transform.parent.position.x + newX, animator.transform.parent.position.y + newY);
                }
                specialMove.StartMoveToPosition(targetPos, moveType, accelerationType, moveSpeed, stopOnGround, arcHeight, false, false);
            }
            else // 목표 : down
            {
                rand = Random.Range(0, 2);
                if (rand == 0)
                {
                    float newX = baseX * -1f;
                    float newY = baseY * -1f;
                    targetPos = new Vector2(animator.transform.parent.position.x + newX, animator.transform.parent.position.y + newY);
                }
                else
                {
                    float newX = baseX * 1f;
                    float newY = baseY * -1f;
                    targetPos = new Vector2(animator.transform.parent.position.x + newX, animator.transform.parent.position.y + newY);
                }
                specialMove.StartMoveToPosition(targetPos, moveType, accelerationType, moveSpeed, stopOnGround, arcHeight, false, false);
            }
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
            if (useRandom)
            {
                rand = Random.Range(0, 2);
                if (rand == 0)
                {
                    animator.SetTrigger(rand0Trigger);
                }
                else
                {
                    animator.SetTrigger(rand1Trigger);
                }
            }
            else
            {
                animator.SetTrigger(nextTrigger);
            }
            moveStarted = false; // 중복 실행 방지
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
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
