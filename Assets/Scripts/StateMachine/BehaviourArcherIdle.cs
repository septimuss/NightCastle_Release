using UnityEngine;

public class BehaviourArcherIdle : StateMachineBehaviour
{
    public string dash = "dash";
    public string attack = "attack";
    public string arrowrain = "arrowrain";
    [SerializeField] public float dashDistance;

    [Header("Arrow Rain Branch")]
    [SerializeField] private bool useArrowRainBeforeDashOnLevel3 = true;
    [SerializeField] private bool useArrowRainBeforeDashOnLevel4 = true;

    private BehaviourEnemyEntry entry;
    private bool transitionRequested;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        transitionRequested = false;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (transitionRequested)
        {
            return;
        }

        entry.groundCheck.GroundChecking();
        if (!entry.groundCheck.grounded)
        {
            return;
        }

        if (entry.sightCheck.target == null)
        {
            return;
        }

        Transform target = entry.sightCheck.target.transform;
        entry.enemyController.TrackingTarget(target);

        if (!entry.enemyController.Attackable(target))
        {
            return;
        }

        if (entry.enemyController.DistanceCheck(target, dashDistance))
        {
            transitionRequested = true;
            animator.SetTrigger(ShouldUseArrowRainBeforeDash() ? arrowrain : dash);
        }
        else
        {
            transitionRequested = true;
            animator.SetTrigger(attack);
        }
    }

    private bool ShouldUseArrowRainBeforeDash()
    {
        if (entry == null || entry.statsManager == null)
        {
            return false;
        }

        switch (entry.statsManager.currentLevel)
        {
            case 3:
                return useArrowRainBeforeDashOnLevel3;

            case 4:
                return useArrowRainBeforeDashOnLevel4;
            case 5:
                return useArrowRainBeforeDashOnLevel4;
            case 6:
                return useArrowRainBeforeDashOnLevel4;

            default:
                return false;
        }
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
