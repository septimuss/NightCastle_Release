using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SaberJump : StateMachineBehaviour
{
    public float jumpTime;
    public float jumpPower;
    private float timer;
    private BehaviourEnemyEntry entry;
    private FXManager effect;
    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (effect == null && animator.TryGetComponent(out FXManager _effect))
        {
            effect = _effect;
        }
        if (entry.sightCheck.target != null)
        {
            entry.enemyController.TrackingTarget(entry.sightCheck.target.transform);
        }
        timer = jumpTime;
        entry.rigidbody.linearVelocity = new Vector2(animator.transform.parent.localScale.x * entry.enemyController.moveSpeed, jumpPower);
        effect.CreateDust();
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer <= 0)
        {
            effect.CreateDust();
            animator.SetTrigger("firebomb");
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
