using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourSwordbatTracking : StateMachineBehaviour
{
    private BehaviourEnemyEntry entry;
    private Transform swordbat;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (swordbat == null)
        {
            swordbat = entry.enemyController.gameObject.transform;
        }
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(entry.sightCheck.target != null)
        {
            Transform targetT = entry.sightCheck.target.transform;
            entry.enemyController.TrackingTarget(targetT);
            entry.enemyController.ChangeVelocity(2f);
            float distanceX = Mathf.Abs(targetT.transform.position.x - swordbat.position.x);
            if(distanceX < entry.enemyController.attackRange)
            {
                entry.enemyController.ChangeVelocity(0f);
                animator.SetTrigger("attack");
            }
        }
        else
        {
            animator.SetBool("tracking", false);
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
