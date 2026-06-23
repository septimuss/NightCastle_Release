using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class BehaviourWizardCast : StateMachineBehaviour
{
    [Header("level1")]
    [SerializeField] public float castTime1;
    [Header("level2")]
    [SerializeField] public float castTime2;
    [Header("level3")]
    [SerializeField] public float castTime3;
    [Header("level4")]
    [SerializeField] public float castTime4;
    public string attack = "attack";
    public string idle = "idle";
    private float castTime;
    private float timer;
    private BehaviourEnemyEntry entry;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        switch (entry.statsManager.currentLevel)
        {
            case 1:
                castTime = castTime1;
                break;
            case 2:
                castTime = castTime2;
                break;
            case 3:
                castTime = castTime3;
                break;
            case 4:
                castTime = castTime4;
                break;
            default:
                castTime = castTime4;
                break;
        }
        timer = castTime;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry.sightCheck.target != null)
        {
            Transform target = entry.sightCheck.target.transform;
            entry.enemyController.TrackingTarget(target);
            if (timer <= 0)
            {
                animator.SetTrigger(attack);
                timer = 9999;
            }
            else
            {
                timer -= Time.deltaTime;
            }
        }
        else
        {
            animator.SetTrigger(idle);
        }
    }

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    //override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}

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
