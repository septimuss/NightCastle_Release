using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourEnochEntry : StateMachineBehaviour
{
    [HideInInspector] public Rigidbody2D body;
    [HideInInspector] public PlayerGroundCheck groundCheck;
    [HideInInspector] public StatsManager stats;
    [HideInInspector] public PlayerCombat combat;
    [HideInInspector] public PlayerController controller;
    [HideInInspector] public FXManager effect;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator.TryGetComponent(out PlayerCombat _combat))
        {
            combat = _combat;
        }
        if(animator.transform.parent.TryGetComponent(out Rigidbody2D _body))
        {
            body = _body;
        }
        if(animator.transform.parent.TryGetComponent(out PlayerGroundCheck _groundCheck))
        {
            groundCheck = _groundCheck;
        }
        if(animator.transform.parent.TryGetComponent(out StatsManager _stats))
        {
            stats = _stats;
        }
        if(animator.transform.parent.TryGetComponent(out PlayerController _controller))
        {
            controller = _controller;
        }
        if (animator.TryGetComponent(out FXManager _effect))
        {
            effect = _effect;
        }
    }
}
