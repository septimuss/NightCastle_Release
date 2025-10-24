using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourSwordbatAttack : StateMachineBehaviour
{
    [SerializeField] private float gravity;
    [SerializeField] private float delayTime;

    private BehaviourEnemyEntry entry;
    private float timer;
    private float originGravity;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        originGravity = entry.rigidbody.gravityScale;
        entry.presetSwitcher.BodyColliderEnable(false);
        entry.rigidbody.gravityScale = gravity;
        timer = delayTime;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.groundCheck.GroundChecking();
        if (entry.groundCheck.grounded)
        {
            entry.rigidbody.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
            if (timer <= 0)
            {
                entry.rigidbody.gravityScale = originGravity;
                animator.SetBool("return", true);
            }
            else
            {
                timer -= Time.deltaTime;
            }
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.presetSwitcher.BodyColliderEnable(true);
        entry.rigidbody.gravityScale = 0f;
    }
}
