using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SaberDashEnd : StateMachineBehaviour
{
    private float timer;
    public float bombRange;
    private Transform playerPos;
    private BehaviourEnemyEntry entry;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        timer = 0.5f;
        playerPos = GameObject.FindGameObjectWithTag("PlayerBody").GetComponent<Transform>();
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.rigidbody.linearVelocity = new Vector2(0f, 0f);
        Vector3 offset = playerPos.position - animator.transform.position;
        float sqrLen = offset.sqrMagnitude;
        if(timer <= 0f)
        {
            if (sqrLen < bombRange * bombRange)
            {
                animator.SetTrigger("firebomb");
            }
            else
            {
                animator.SetTrigger("idle");
            }
        }
        else
        {
            timer -= Time.deltaTime;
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
