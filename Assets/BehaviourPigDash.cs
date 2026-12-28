using UnityEngine;

public class BehaviourPigDash : StateMachineBehaviour
{
    public float attackRange;
    public float dashDelay;
    private BehaviourEnemyEntry entry;
    private FXManager effect;
    private Transform playerPos;
    private float dustTime;
    private float delayTimer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (animator.TryGetComponent(out FXManager _effect))
        {
            effect = _effect;
        }
        delayTimer = dashDelay;
        dustTime = 0.1f;
        playerPos = DataBase.Instance.playerController.transform;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (delayTimer < 0f)
        {
            entry.enemyController.superArmor = true;
            entry.rigidbody.linearVelocity = new Vector2(animator.transform.parent.localScale.x * entry.enemyController.moveSpeed, 0f);
            Vector2 offset = playerPos.position - animator.transform.position;
            float sqrLen = offset.sqrMagnitude;
            if (BibleRuntime.CanPerceive(entry.enemyController,playerPos) && sqrLen < attackRange * attackRange)
            {
                animator.SetTrigger("attack");
            }
            if (dustTime < 0f)
            {
                effect.CreateDust();
                dustTime = 0.1f;
            }
            else
            {
                dustTime -= Time.deltaTime;
            }
        }
        else
        {
            delayTimer -= Time.deltaTime;
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {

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
