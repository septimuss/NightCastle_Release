using System.Transactions;
using UnityEngine;
using static EnemySpecialMove;

public class EligosFly : StateMachineBehaviour
{
    [Header("이동 좌표 결정")]
    [SerializeField] private bool farFromPlayerX;
    [SerializeField] private bool farFromPlayerY;
    [SerializeField] private bool thunderBreak;
    [SerializeField] private string nextTrigger = "";
    [SerializeField] private Vector2 target;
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
    private Vector2 selfPos;
    private Vector2 targetPos;
    private Transform playerPos;
    private bool moveStarted = false;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        selfPos = animator.transform.parent.position;
        if (specialMove == null)
        {
            animator.transform.parent.TryGetComponent(out specialMove);
        }
        if (effect == null && animator.TryGetComponent(out FXManager _effect))
        {
            effect = _effect;
        }
        if (specialMove.enemyController.sightCheck.target != null)
        {
            playerPos = specialMove.enemyController.sightCheck.target.transform;
        }
        else
        {
            playerPos = DataBase.Instance.playerController.transform;
        }
        if (farFromPlayerX)
        {
            targetPos = FarFromPlayerX();
        }
        else if (farFromPlayerY)
        {
            targetPos = FarFromPlayerY();
        }
        else if (thunderBreak)
        {
            Vector2 resultX = FarFromEligosX();
            Vector2 resultY = CloseFromPlayerY();
            targetPos = new Vector2(resultX.x, resultY.y);
        }
        else
        {
            targetPos = target + offsetX + offsetY;
        }
        specialMove.enemyController.TrackingTarget(playerPos);
        specialMove.StartMoveToPosition(targetPos, moveType, accelerationType, moveSpeed, stopOnGround, arcHeight, false, false);
        effect.DashFX(true, animator.transform.parent.localScale.x);
        effect.CreateDust();
        if (targetPos == VectorUtils.ToV2(animator.transform.parent.position))
        {
            moveStarted = true;
        }
        else
        {
            moveStarted = false;
        }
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
            animator.SetTrigger(nextTrigger);
        }
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        effect.DashFX(false, 0f);
    }
    public Vector2 FarFromPlayerX()
    {
        Vector2 center = new Vector2(910, 172);
        Vector2 right = new Vector2(917, 172);
        Vector2 left = new Vector2(903, 172);
        Vector2 result = VectorUtils.GetFurthest(playerPos.position, center, right, left);
        return result;
    }
    public Vector2 FarFromPlayerY()
    {
        Vector2 center = new Vector2(910, 172);
        Vector2 up = new Vector2(910, 176);
        Vector2 down = new Vector2(910, 168);
        Vector2 result = VectorUtils.GetFurthest(playerPos.position, center, up, down);
        return result;
    }
    public Vector2 CloseFromPlayerY()
    {
        Vector2 center = new Vector2(910, 172);
        Vector2 up = new Vector2(910, 176);
        Vector2 down = new Vector2(910, 168);
        Vector2 result = VectorUtils.GetClosest(playerPos.position, center, up, down);
        return result;
    }
    public Vector2 FarFromEligosX()
    {
        Vector2 center = new Vector2(910, 172);
        Vector2 right = new Vector2(917, 172);
        Vector2 left = new Vector2(903, 172);
        Vector2 result = VectorUtils.GetFurthest(selfPos, center, right, left);
        return result;
    }
}
