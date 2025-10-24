using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourEnochJump : StateMachineBehaviour
{
    private BehaviourEnochEntry entry;
    private float doubleJumpTimer;
    private float jumpPressForce;
    private float lastUpdateTime;
    public float pressInterval;
    public float pressLimit;
    public float perPressForce;


    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnochEntry>();
        }
        lastUpdateTime = 0f;
        jumpPressForce = 0f;
        doubleJumpTimer = entry.controller.doubleJumpStartTime;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry.controller.addforceEnd)
        {
            float currentTime = Time.time;
            if (animator.GetBool("jumpPress") && jumpPressForce < pressLimit)
            {
                if((currentTime - lastUpdateTime) > pressInterval)
                {
                    jumpPressForce += perPressForce;
                    entry.body.AddForce(Vector2.up * entry.controller.jumpSpeed * jumpPressForce, ForceMode2D.Impulse);
                    lastUpdateTime = currentTime;
                }
            }

            if (doubleJumpTimer <= 0f)
            {
                entry.controller.doubleJumpable = true;
            }
            else
            {
                doubleJumpTimer -= Time.deltaTime;
            }
            if (entry.controller.inputmove != 0)
            {
                entry.controller.Rotation();
                entry.body.linearVelocity = new Vector2(entry.controller.inputmove * entry.controller.moveSpeed, entry.body.linearVelocity.y);
            }
            else
            {
                entry.body.linearVelocity = new Vector2(0f, entry.body.linearVelocity.y);
            }
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animator.SetBool("jump", false);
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
