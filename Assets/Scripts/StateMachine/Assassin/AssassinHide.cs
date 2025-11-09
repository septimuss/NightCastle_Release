using UnityEngine;

public class AssassinHide : StateMachineBehaviour
{
    [SerializeField] private float minDuration;
    [SerializeField] private float maxDuration;
    [Header("페이즈 설정")]
    [SerializeField] private float phaseChangeHP = 0.5f;
    [SerializeField] private string normalPhase;
    [SerializeField] private string ragePhase;
    private BehaviourEnemyEntry entry;
    private EnemySpecialMove specialMove;
    private bool moveStarted = false;
    private float duration;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (specialMove == null)
        {
            specialMove = animator.transform.parent.GetComponent<EnemySpecialMove>();
        }
        moveStarted = false;
        entry.statsManager.IgnoreHitSwitch(true);
        duration = Random.Range(minDuration, maxDuration);
        specialMove.StartHold(duration);
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (specialMove.IsMoving)
        {
            moveStarted = true;
        }
        else if (moveStarted) // 이동이 시작되었다가 끝난 경우에만
        {
            entry.statsManager.IgnoreHitSwitch(false);
            if (entry.statsManager.stats.currentHp < entry.statsManager.stats.maxHp * phaseChangeHP)
            {
                animator.SetTrigger(ragePhase);
            }
            else
            {
                animator.SetTrigger(normalPhase);
            }
            moveStarted = false; // 중복 실행 방지
        }
    }
    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        specialMove.StopMove();
        moveStarted = false;
    }
}
