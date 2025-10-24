using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class BehaviourCrossIdle : StateMachineBehaviour
{
    [SerializeField] private bool useInstantRotation = false;
    [SerializeField] private bool bodyCollider = true;
    [SerializeField] private bool immotal = false;
    [SerializeField] private float idleTime = 5f;
    private float timer;
    private EnemyController enemyController;
    private HitboxPresetSwitcher presetSwitcher;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator.transform.parent.TryGetComponent(out EnemyController _enemyController))
        {
            enemyController = _enemyController;
        }
        if (presetSwitcher == null)
        {
            animator.TryGetComponent(out presetSwitcher);
        }
        if (enemyController.transform.localScale.x == -1)
        {
            enemyController.Rotation();
        }
        if (useInstantRotation)
        {
            enemyController.instantRotation = true;
        }
        if (immotal)
        {
            enemyController.statsManager.IgnoreDamageSwitch(true);
        }
        if (bodyCollider)
        {
            presetSwitcher.BodyColliderEnable(true);
        }
        enemyController.clampRotation = false;
        timer = idleTime;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer > 0f)
        {
            enemyController.RotateToTarget();
            timer -= Time.deltaTime;
        }
        else
        {
            animator.SetTrigger("fly");
            timer = idleTime; // Reset timer for next idle state
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (useInstantRotation)
        {
            enemyController.instantRotation = false;
        }
        enemyController.clampRotation = true;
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
