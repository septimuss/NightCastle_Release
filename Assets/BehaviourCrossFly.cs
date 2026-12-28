using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class BehaviourCrossFly : StateMachineBehaviour
{
    [SerializeField] private float flyTime;
    [SerializeField] private string nextAnimation;
    [SerializeField] private bool useIllusion;
    [Header("Cross accelerate Settings")]
    [SerializeField] private bool flyAccelerate;
    [SerializeField] private float accelerateSpeed;
    [SerializeField] private float maxSpeed;
    [Header("Cross homing Settings")]
    [SerializeField] private bool homingToTarget;
    [SerializeField] private float homingRotate;
    [Header("Fall Attack")]
    [SerializeField] private bool useAttack;
    [SerializeField] private float attackDelay;
    [SerializeField] private float homingSpeed;

    private float flyTimer;
    private float attackTimer;
    private Transform playerPos;

    private EnemyController enemyController;
    private FXManager effect;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(enemyController == null)
        {
            animator.transform.parent.TryGetComponent(out enemyController);
        }
        if (useIllusion)
        {
            animator.TryGetComponent(out effect);
            effect.DashFX(true, animator.transform.parent.localScale.x);
        }
        if (flyAccelerate)
        {
            enemyController.CoAccelerate(accelerateSpeed, maxSpeed, true);
        }
        if (flyTime > 0f)
        {
            flyTimer = flyTime;
        }
        if (useAttack)
        {
            attackTimer = attackDelay;
            playerPos = DataBase.Instance.playerController.transform;
        }
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (useAttack)
        {
            if (attackTimer <= 0f)
            {
                attackTimer = 999f;
                enemyController.enemyCombat.HomingAttack(1, 0, playerPos, 1, 5, -2, homingSpeed);
                enemyController.enemyCombat.HomingAttack(2, 0, playerPos, -1, -5, -2, homingSpeed);
                enemyController.enemyCombat.HomingAttack(3, 0, playerPos, 1, 5, -5, homingSpeed);
                enemyController.enemyCombat.HomingAttack(4, 0, playerPos, -1, -5, -5, homingSpeed);
                enemyController.enemyCombat.HomingAttack(5, 0, playerPos, 1, 5, -8, homingSpeed);
                enemyController.enemyCombat.HomingAttack(6, 0, playerPos, -1, -5, -8, homingSpeed);
            }
            else
            {
                attackTimer -= Time.deltaTime;
            }
        }
        if (flyTimer > 0f)
        {
            flyTimer -= Time.deltaTime;
            if (homingToTarget && enemyController.sightCheck && enemyController.sightCheck.target)
            {
                enemyController.HomingToTarget(enemyController.sightCheck.target.transform, homingRotate);
            }
        }
        else
        {
            if (nextAnimation != "")
            {
                enemyController.StopCoAccelerate();
                animator.SetTrigger(nextAnimation);
            }
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        enemyController.ResetRotation();
        if (useIllusion)
        {
            effect.DashFX(false, 1f);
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
