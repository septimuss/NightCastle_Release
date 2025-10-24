using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourArcherIdle : StateMachineBehaviour
{
    public string dash = "dash";
    public string attack = "attack";
    [SerializeField] public float dashDistance;
    private BehaviourEnemyEntry entry;
    

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.groundCheck.GroundChecking();
        if (entry.groundCheck.grounded)
        {
            if (entry.sightCheck.target != null)
            {
                entry.enemyController.TrackingTarget(entry.sightCheck.target.transform);
                if (entry.enemyController.Attackable(entry.sightCheck.target.transform))
                {
                    if(entry.enemyController.DistanceCheck(entry.sightCheck.target.transform, dashDistance))
                    {
                        animator.SetTrigger(dash);
                    }
                    else
                    {
                        animator.SetTrigger(attack);
                    }
                }
            }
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
