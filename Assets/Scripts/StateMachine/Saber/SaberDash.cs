using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SaberDash : StateMachineBehaviour
{
    public float attackRange;
    private BehaviourEnemyEntry entry;
    private FXManager effect;
    private Transform playerPos;
    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (animator.TryGetComponent(out FXManager _effect))
        {
            effect = _effect;
        }
        effect.DashFX(true, animator.transform.parent.localScale.x);
        playerPos = DataBase.Instance.playerController.transform;
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.blockCheck.BlockedCheck();
        if (entry.blockCheck.blocked)
        {
            entry.enemyController.Rotation();
        }
        entry.rigidbody.linearVelocity = new Vector2(animator.transform.parent.localScale.x * entry.enemyController.moveSpeed, 0f);
        //controller.transform.Translate(controller.moveDir * controller.moveSpeed * Time.deltaTime, 0f, 0f);
        Vector2 offset = playerPos.position - animator.transform.position;
        float sqrLen = offset.sqrMagnitude;
        if (sqrLen < attackRange * attackRange)
        {
            animator.SetTrigger("melee");
        }
        else if (entry.sightCheck.target == null)
        {
            animator.SetTrigger("dashend");
        }
    }

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        effect.DashFX(false, 0f);
    }
}
