using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourSwordbatBack : StateMachineBehaviour
{
    private BehaviourEnemyEntry entry;
    private Transform origin;
    private Transform swordbat;
    private bool dir; // true면 현재 위치가 원래 위치보다 크다. false면 작다.
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (origin == null)
        {
            origin = entry.enemyController.originTransform;
        }
        if(swordbat == null)
        {
            swordbat = entry.enemyController.gameObject.transform;
        }
        entry.enemyController.TrackingTarget(origin);
    }


    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (Mathf.Abs(swordbat.position.x - origin.position.x) < 0.1f)
        {
            entry.enemyController.ChangeVelocity(0f);
            entry.rigidbody.MovePosition(origin.position);
            animator.SetTrigger("idle");
        }
        else
        {
            entry.enemyController.ChangeVelocity(1f);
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
