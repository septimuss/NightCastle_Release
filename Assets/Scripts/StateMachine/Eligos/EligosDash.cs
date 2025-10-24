using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EligosDash : StateMachineBehaviour
{
    [Header("dashTimeRandamRange")]
    public float min;
    public float max;
    private float dashTime;
    private BehaviourEnemyEntry entry;
    private EnemyCombat combat;
    private FXManager effect;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (combat == null && animator.TryGetComponent(out EnemyCombat _combat))
        {
            combat = _combat;
        }
        if (effect == null && animator.TryGetComponent(out FXManager _effect))
        {
            effect = _effect;
        }
        dashTime = Random.Range(min, max);
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        effect.CreateDust();
        entry.rigidbody.linearVelocity = new Vector2(animator.transform.parent.localScale.x * entry.enemyController.moveSpeed, 0f);
        entry.blockCheck.BlockedCheck();
        if (entry.blockCheck.blocked)
        {
            entry.enemyController.Rotation();
        }
        if (dashTime <= 0)
        {
            animator.SetTrigger("idle");
        }
        else
        {
            dashTime -= Time.deltaTime;
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.rigidbody.linearVelocity = Vector2.zero;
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
