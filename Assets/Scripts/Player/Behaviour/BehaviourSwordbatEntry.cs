using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourSwordbatEntry : StateMachineBehaviour
{
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        Rigidbody2D body = animator.GetComponentInParent<Rigidbody2D>();
        body.gravityScale = 0f;
    }
}
