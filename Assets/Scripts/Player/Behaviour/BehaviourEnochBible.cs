using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourEnochBible : StateMachineBehaviour
{
    private BehaviourEnochEntry entry;
    public int magicId;
    public string fxName;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnochEntry>();
        }
        entry.controller.castFinished = false;
        entry.controller.NotifyBibleAnimationEntered(magicId);
        // Only the selected Bible's wind-up owns the preview.
        if (magicId == HolyPathBeam.Id)
            entry.controller.BeginHolyPathPreview();
        entry.effect.PlayFX(fxName, entry.controller.castFXTransform);
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    //override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (magicId == HolyPathBeam.Id)
            entry.controller.ReleaseHolyPath();
        else
            entry.controller.MagicCast(magicId);
        entry.controller.NotifyBibleAnimationExited(magicId);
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
