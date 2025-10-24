using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AssassinIdle : StateMachineBehaviour
{
    [SerializeField] private float minTimer;
    [SerializeField] private float maxTimer;
    [SerializeField] private float attackRange;
    [Header("TeleportPos")]
    [SerializeField] private Vector2 right;
    [SerializeField] private Vector2 left;
    [SerializeField] private Vector2 center;
    private int rand;
    private Transform playerPos;
    private BehaviourEnemyEntry entry;
    private float timer;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        timer = Random.Range(minTimer, maxTimer);
        if (entry.sightCheck.target != null)
        {
            playerPos = entry.sightCheck.target.transform;
        }
    }
    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (playerPos != null)
        {
            entry.enemyController.TrackingTarget(playerPos);
        }
        Vector3 attackRangeCheck = playerPos.position - animator.transform.position;
        float sqrLen = attackRangeCheck.sqrMagnitude;
        if (timer <= 0)
        {
            if (sqrLen > attackRange * attackRange)
            {
                rand = Random.Range(0, 3);
                if (rand == 0)
                {
                    animator.SetTrigger("gotoPlayerAir");
                }
                else if (rand == 1)
                {
                    animator.SetTrigger("gotoPlayer");
                }
                else
                {
                    animator.SetTrigger("range");
                }
            }
            else
            {
                rand = Random.Range(0, 2);
                // 플레이어에게서 가장 먼 곳으로
                if (rand == 0)
                {
                    Vector2 targetPos = VectorUtils.GetFurthest(animator.transform.position, right, left, center);
                    if (targetPos == right)
                    {
                        animator.SetTrigger("right");
                    }
                    else if (targetPos == left)
                    {
                        animator.SetTrigger("left");
                    }
                    else
                    {
                        animator.SetTrigger("center");
                    }
                }
                else
                {
                    // 거리따지지않고 랜덤으로
                    rand = Random.Range(0, 3);
                    if (rand == 0)
                    {
                        animator.SetTrigger("right");
                    }
                    else if (rand == 1)
                    {
                        animator.SetTrigger("left");
                    }
                    else
                    {
                        animator.SetTrigger("center");
                    }
                }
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

    }
    //}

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
