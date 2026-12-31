using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourZombieAttack : StateMachineBehaviour
{
    [SerializeField] private float delayTime;
    private EnemyCombat combat;
    private float timer;
    private float dir;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (combat == null)
        {
            animator.TryGetComponent(out combat);
        }
        timer = delayTime;
        dir = animator.transform.parent.localScale.x;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(timer < 0f)
        {
            combat.RangeAttack(0, 0, dir, 0f, 0f);
            timer = 3f;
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
