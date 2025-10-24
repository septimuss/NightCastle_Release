using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourGroundEnemyRetreat : StateMachineBehaviour
{
    [SerializeField] private float minTimer;
    [SerializeField] private float maxTimer;
    private float timer;
    private bool cliffcheck;
    private bool blockcheck;

    private BehaviourEnemyEntry entry;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        timer = Random.Range(minTimer, maxTimer);
        animator.SetFloat("timer", timer);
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
            }
            if (timer < 0)
            {
                if (entry.sightCheck.target != null)
                {
                    if (entry.enemyController.Attackable(entry.sightCheck.target.transform))
                    {
                        animator.SetTrigger("attack");
                    }
                    else
                    {
                        animator.SetFloat("timer", timer);
                    }
                }
                else
                {
                    animator.SetFloat("timer", timer);
                }
            }
            else
            {
                timer -= Time.deltaTime;
                if (blockcheck || cliffcheck)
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
                    entry.enemyController.ChangeVelocity(-0.75f);
                }
            }
        }
    }

    //override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{

    //}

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
