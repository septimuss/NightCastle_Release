using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourHoundAttack : StateMachineBehaviour
{
    [SerializeField] float forceX;
    [SerializeField] float forceY;
    [SerializeField] float attackDelay;
    private BehaviourEnemyEntry entry;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        entry.enemyController.superArmor = true;
        entry.presetSwitcher.BodyColliderEnable(false);
        timer = attackDelay;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(timer < 0)
        {
            entry.rigidbody.AddForce(new Vector2(forceX * entry.groundCheck.gameObject.transform.localScale.x, forceY), ForceMode2D.Impulse);
            timer = 9999f;
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.enemyController.superArmor = false;
        entry.presetSwitcher.BodyColliderEnable(true);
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
