using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourAirEnemyTracking : StateMachineBehaviour
{
    [SerializeField] public float attackCoolTime;
    private BehaviourEnemyEntry entry;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        timer = attackCoolTime;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry.sightCheck.target != null)
        {
            Transform target = entry.sightCheck.target.transform;
            entry.enemyController.TrackingTarget(target);
            if (entry.enemyController.Attackable(target) && timer <= 0)
            {
                animator.SetTrigger("attack");
            }
            else
            {
                timer -= Time.deltaTime;
                if (!entry.enemyController.Attackable(target))
                {
                    entry.enemyController.FlyToTarget(target.position);
                }
            }
        }
        else
        {
            animator.SetBool("tracking", false);
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animator.SetBool("tracking", false);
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
