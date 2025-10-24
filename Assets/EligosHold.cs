using UnityEngine;

public class EligosHold : StateMachineBehaviour
{
    [Header("Hold Settings")]
    [SerializeField] private float holdDuration;
    [SerializeField] private bool useRandomDuration = false;
    [SerializeField] private float minDuration;
    [SerializeField] private float maxDuration;
    [Header("Judge Settings")]
    [SerializeField] private bool findPlayerFromX; // X축에서 가장 멀리 있는 대상이 플레이어
    [SerializeField] private bool findPlayerFromY; // Y축에서 가장 멀리 있는 대상이 플레이어
    [SerializeField] private Vector2 center;
    [SerializeField] private Vector2 offsetX;
    [SerializeField] private Vector2 offsetY;
    [SerializeField] private string[] triggers; // 0은 가장 멀리있을때 1~2는 아닐때 3은 액션카운트 3일때

    private EnemySpecialMove specialMove;
    private Transform playerPos;
    private int rand;
    private Vector2 currentPlayerPos;
    private bool moveStarted = false;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (specialMove == null)
        {
            animator.transform.parent.TryGetComponent(out specialMove);
        }
        if (useRandomDuration)
        {
            holdDuration = Random.Range(minDuration, maxDuration);
        }
        if (specialMove.enemyController.sightCheck.target != null)
        {
            playerPos = specialMove.enemyController.sightCheck.target.transform;
        }
        else
        {
            playerPos = DataBase.Instance.playerController.transform;
        }

        var count = animator.GetBehaviour<BehavioutCount>();
        if (count.enterCount == 3)
        {
            count.enterCount = 0;
            animator.SetTrigger(triggers[3]);
        }
        else
        {
            specialMove.StartHold(holdDuration, false, false);
        }
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        // 이동이 시작되었고, 이제 끝났을 때만 트리거
        if (specialMove.IsMoving)
        {
            specialMove.enemyController.TrackingTarget(playerPos);
            moveStarted = true;
        }
        else if (moveStarted) // 이동이 시작되었다가 끝난 경우에만
        {
            moveStarted = false; // 중복 실행 방지
            if (findPlayerFromX)
            {
                currentPlayerPos = GetFurthestX(animator.transform.parent.position);
            }
            if (findPlayerFromY)
            {
                currentPlayerPos = GetFurthestY(animator.transform.parent.position);
            }
            if (currentPlayerPos == VectorUtils.ToV2(playerPos.position))
            {
                // 가장 멀리 있는 대상이 플레이어면 액션
                animator.SetTrigger(triggers[0]);
            }
            else
            {
                // 아니면 1또는 2 (2가 있을 경우)
                if (triggers.Length > 2)
                {
                    rand = Random.Range(0, 2);
                    if (rand == 0)
                    {
                        animator.SetTrigger(triggers[1]);
                    }
                    else
                    {
                        animator.SetTrigger(triggers[2]);
                    }
                }
                else
                {
                    animator.SetTrigger(triggers[1]);
                }
            }
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {

    }

    public Vector2 GetFurthestX(Vector2 self)
    {
        Vector2 result = VectorUtils.GetFurthest(self, playerPos.position, center + offsetX, center - offsetX);
        return result;
    }
    public Vector2 GetFurthestY(Vector2 self)
    {
        Vector2 result = VectorUtils.GetFurthest(self, playerPos.position, center + offsetY, center - offsetY);
        return result;
    }
}
