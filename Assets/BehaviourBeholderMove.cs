using UnityEngine;
using static EnemySpecialMove;

public class BehaviourBeholderMove : StateMachineBehaviour
{
    [Header("플레이어 좌표로 이동")]
    [SerializeField] private bool usePlayerPos = false;
    [SerializeField] private float height;
    [Header("targetPos + 랜덤 좌표로 이동")]
    [SerializeField] private bool useRandomPos = false;
    [SerializeField] private int minXPos;
    [SerializeField] private int maxXPos;
    [SerializeField] private int minYPos;
    [SerializeField] private int maxYPos;
    [Header("고정 좌표로 이동")]
    [SerializeField] private Vector2 targetPos;
    [SerializeField] private MoveType moveType = MoveType.Straight;
    [SerializeField] private AccelerationType accelerationType = AccelerationType.Constant;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private bool stopOnGround = false; // 그라운드 검출시 정지
    [SerializeField] private float arcHeight = 3f; // 포물선 높이
    [Header("Hold Settings")]
    [SerializeField] private bool useHold = false;
    [SerializeField] private float holdDuration;
    [SerializeField] private bool useRandomDuration = false;
    [SerializeField] private float minDuration;
    [SerializeField] private float maxDuration;
    [Header("Camera Shake Settings")]
    [SerializeField] private bool shakeOnStart = false; // 이동 시작 시 쉐이킹
    [SerializeField] private bool shakeOnEnd = false;   // 이동 종료 시 쉐이킹
    [Header("다음 애니메이션 (공통)")]
    [SerializeField] private string nextAnimation;

    private EnemySpecialMove specialMove;
    private EnemyController enemyController;
    private bool moveStarted = false;
    private Vector2 moveToPos;
    private float timer;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        moveToPos = targetPos;
        // 컴포넌트 참조 (Animator는 SpriteObject에 있으므로 부모에서 가져와야 함)
        if (specialMove == null)
        {
            specialMove = animator.transform.parent.GetComponent<EnemySpecialMove>();
            enemyController = animator.transform.parent.GetComponent<EnemyController>();
        }

        if (specialMove != null && enemyController != null)
        {
            moveStarted = false;
            if (useHold)
            {
                if (useRandomDuration)
                {
                    holdDuration = Random.Range(minDuration, maxDuration);
                }
                specialMove.StartHold(holdDuration, shakeOnStart, shakeOnEnd);
            }
            else
            {
                if (usePlayerPos && BibleRuntime.CanPerceive(enemyController,DataBase.Instance.playerController.transform))
                {
                    moveToPos = new Vector2(DataBase.Instance.playerController.transform.position.x, DataBase.Instance.playerController.transform.position.y + height);
                }
                if (useRandomPos)
                {
                    int randomX = Random.Range(minXPos, maxXPos + 1);
                    int randomY = Random.Range(minYPos, maxYPos + 1);
                    if (usePlayerPos && BibleRuntime.CanPerceive(enemyController,DataBase.Instance.playerController.transform))
                    {
                        moveToPos = new Vector2(moveToPos.x + randomX, moveToPos.y + randomY);
                    }
                    else
                    {
                        moveToPos = new Vector2(targetPos.x + randomX, targetPos.y + randomY);
                    }
                }
                // 텔레포트 타입은 애니메이션이 종료된 이후에 specialMove 실행
                if (moveType != MoveType.Teleport)
                {
                    specialMove.StartMoveToPosition(moveToPos, moveType, accelerationType, moveSpeed, stopOnGround, arcHeight, shakeOnStart, shakeOnEnd);
                    //specialMove.DynamicTarget = enemyController.sightCheck.target.transform;
                    //specialMove.StartMoveToTarget();
                }
                else
                {
                    timer = stateInfo.length;
                }
            }
        }
    }
    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (moveType != MoveType.Teleport)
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
                moveStarted = false; // 중복 실행 방지
            }
        }
        else
        {
            // 텔레포트 타입은 애니메이션이 종료된 이후에 specialMove 실행
            if (timer < 0)
            {
                timer = 999f;
                specialMove.StartMoveToPosition(moveToPos, moveType, accelerationType, moveSpeed, stopOnGround, arcHeight, shakeOnStart, shakeOnEnd);
                animator.SetTrigger(nextAnimation);
            }
            else
            {
                timer -= Time.deltaTime;
            }
        }
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        specialMove.StopMove();
        moveStarted = false;
    }
}
