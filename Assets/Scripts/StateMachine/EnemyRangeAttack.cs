using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyRangeAttack : StateMachineBehaviour
{
    public int bulletId = 1;
    public float cooltime;
    public float velocityX;
    public float velocityY;

    private float timer;
    private EnemyCombat enemyCombat;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        timer = cooltime;
        if (enemyCombat == null)
        {
            enemyCombat = animator.GetComponent<EnemyCombat>();
        }
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(timer <= 0)
        {
            enemyCombat.RangeAttack(bulletId, 0, animator.transform.parent.localScale.x, velocityX, velocityY);
            timer = 5000f;
        }
        else
        {
            timer -= Time.deltaTime;
        }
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
