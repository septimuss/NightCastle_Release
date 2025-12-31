using UnityEngine;
using static EnemySpecialMove;

public class EligosAssault : StateMachineBehaviour
{
    [Header("어설트 세팅")]
    [SerializeField] private bool toPlayer;
    [SerializeField] private Vector2 centerGround;
    [SerializeField] private MoveType moveType = MoveType.Straight;
    [SerializeField] private AccelerationType accelerationType = AccelerationType.Constant;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private bool stopOnGround = false; // 그라운드 검출시 정지
    [SerializeField] private float arcHeight = 3f; // 포물선 높이
    [SerializeField] private string nextTrigger = ""; // 다음 애니메이션 트리거 이름

    private Transform playerPos;
    private EnemySpecialMove specialMove;
    private FXManager effect;
    private bool moveStarted = false;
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
        if (specialMove.enemyController.sightCheck.target != null)
        {
            playerPos = specialMove.enemyController.sightCheck.target.transform;
        }
        else
        {
            playerPos = DataBase.Instance.playerController.transform;
        }
        if (toPlayer)
        {
            Vector2 playerDir = new Vector2(playerPos.position.x, centerGround.y);
            specialMove.StartMoveToPosition(playerDir, moveType, accelerationType, moveSpeed, stopOnGround, arcHeight, false, true);
        }
        else
        {
            specialMove.StartMoveToPosition(centerGround, moveType, accelerationType, moveSpeed, stopOnGround, arcHeight, false, true);
        }
        effect.DashFX(true, animator.transform.parent.localScale.x);
        effect.CreateDust();
        moveStarted = false;
    }
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        // 이동이 시작되었고, 이제 끝났을 때만 트리거
        if (specialMove.IsMoving)
        {
            specialMove.enemyController.RotateToMoveDirection();
            moveStarted = true;
        }
        else if (moveStarted) // 이동이 시작되었다가 끝난 경우에만
        {
            specialMove.enemyController.ResetRotation();
            animator.SetTrigger(nextTrigger);
            moveStarted = false; // 중복 실행 방지
        }
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        specialMove.enemyController.ResetRotation();
        effect.DashFX(false, 0f);
    }
}
