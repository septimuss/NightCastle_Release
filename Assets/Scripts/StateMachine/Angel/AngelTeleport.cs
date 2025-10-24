using UnityEngine;
using static EnemySpecialMove;

public class AngelTeleport : StateMachineBehaviour
{
    [Header("±‚¡ÿ ¡¬«•")]
    [SerializeField] private string endTrigger;
    [SerializeField] private float delayTime;
    [SerializeField] private float baseY;
    [SerializeField] private Vector2 rightUp;
    [SerializeField] private Vector2 leftUp;
    [SerializeField] private Vector2 centerUp;
    [SerializeField] private Vector2 rightDown;
    [SerializeField] private Vector2 leftDown;
    [SerializeField] private Vector2 centerDown;
    private EnemySpecialMove specialMove;
    private Vector2 targetPos;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (specialMove == null)
        {
            animator.transform.parent.TryGetComponent(out specialMove);
        }
        var count = animator.GetBehaviour<BehavioutCount>();
        if (count.enterCount == 3)
        {
            count.enterCount = 0;
            specialMove.StartMoveToPosition(centerDown, MoveType.Teleport);
            specialMove.enemyController.statsManager.IgnoreDamageSwitch(false);
            animator.SetTrigger(endTrigger);
        }
        else
        {
            timer = delayTime;
        }
        specialMove.enemyController.StopCoAccelerate();
        specialMove.enemyController.instantRotation = true;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer > 0)
        {
            timer -= Time.deltaTime;
        }
        else
        {
            timer = delayTime;
            if (animator.transform.parent.position.y <= baseY)
            {
                targetPos = VectorUtils.GetClosest(animator.transform.parent.position, rightDown, leftDown, centerDown);
            }
            else
            {
                targetPos = VectorUtils.GetClosest(animator.transform.parent.position, rightUp, leftUp, centerUp);
            }
            specialMove.StartMoveToPosition(targetPos, MoveType.Teleport);
            animator.SetTrigger("rotate");
        }
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        specialMove.enemyController.ResetRotation();
    }
}
