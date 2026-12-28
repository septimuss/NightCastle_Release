using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourEnochCasting : StateMachineBehaviour
{
    private BehaviourEnochEntry entry;
    public string fxName;
    public float castDelay;
    public float castFillPerSecond = 120f; // 기존 60fps * 2f = 120f/sec 기준 보존
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnochEntry>();
        }
        if (entry.controller.TryGetComponent(out BibleRuntime runtime))
        {
            runtime.Reveal("casting");
            runtime.Cancel();
        }
        entry.body.linearVelocity = Vector3.zero;
        entry.effect.PlayFX(fxName, animator.transform.parent);
        entry.controller.CastingBarSwitch(true);
        entry.controller.jumpable = false;
        timer = castDelay;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer <= 0f)
        {
            if (animator.GetBool("cast"))
            {
                entry.controller.currentCastTime += castFillPerSecond * Time.deltaTime;
                if (entry.controller.currentCastTime >= entry.controller.castTime)
                {
                    entry.controller.CheckCastableMagic();
                }
            }
            else
            {
                animator.SetBool("cast", false);
            }
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.effect.Clear();
        entry.controller.castFinished = false;
        entry.controller.CastingBarSwitch(false);
        entry.controller.currentCastTime = 0f;
        entry.controller.NotifyCastingStateExited();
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
