using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourJavelinTracking : StateMachineBehaviour
{
    [SerializeField] public float attackCoolTime;
    [SerializeField] public float runawayDistance;

    private BehaviourEnemyEntry entry;
    private float timer;
    private bool cliffcheck;
    private bool blockcheck;

    //OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        timer = attackCoolTime;
        cliffcheck = true;
        blockcheck = true;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.groundCheck.GroundChecking();
        if (entry.groundCheck.grounded)
        {
            if (entry.sightCheck.target != null)
            {
                entry.enemyController.TrackingTarget(entry.sightCheck.target.transform);
                if (entry.enemyController.Attackable(entry.sightCheck.target.transform) && timer <= 0)
                {
                    entry.enemyController.ChangeVelocity(0f);
                    animator.SetTrigger("attack");
                }
                else
                {
                    timer -= Time.deltaTime;
                    if (entry.enemyController.DistanceCheck(entry.sightCheck.target.transform, runawayDistance))
                    {
                        if(blockcheck || cliffcheck)
                        {
                            entry.blockCheck.BlockedCheck();
                            entry.blockCheck.CliffCheck();
                        }

                        if (entry.blockCheck.blocked || entry.blockCheck.cliff)
                        {
                            entry.enemyController.ChangeVelocity(0f);
                            cliffcheck = false;
                            blockcheck = false;
                        }
                        else
                        {
                            entry.sightCheck.targetable = false;
                            entry.enemyController.Rotation();
                            entry.enemyController.ChangeVelocity(2f);
                        }
                    }
                    else
                    {
                        entry.enemyController.ChangeVelocity(0f);
                    }
                }
            }
            else
            {
                animator.SetBool("tracking", false);
            }
        }
        else
        {
            entry.enemyController.ChangeVelocity(0f);
        }
    }

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.sightCheck.targetable = true;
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
