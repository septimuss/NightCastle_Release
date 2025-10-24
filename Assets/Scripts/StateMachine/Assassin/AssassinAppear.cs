using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class AssassinAppear : StateMachineBehaviour
{
    public float attackRange;
    [Header("TeleportPos")]
    [SerializeField] private Vector2 right;
    [SerializeField] private Vector2 left;
    [SerializeField] private Vector2 center;
    private float timer;
    private int rand;
    private Transform playerPos;
    private BehaviourEnemyEntry entry;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        timer = stateInfo.length;
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (entry.sightCheck.target != null)
        {
            playerPos = entry.sightCheck.target.transform;
        }
        else
        {
            playerPos = DataBase.Instance.playerController.transform;
        }
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer <= 0)
        {
            Vector3 offset = playerPos.position - animator.transform.parent.position;
            float sqrLen = offset.sqrMagnitude;
            if (sqrLen < attackRange * attackRange)
            {
                animator.SetTrigger("melee");
            }
            else
            {
                rand = Random.Range(0, 2);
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
                    animator.SetTrigger("range");
                }
            }
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.enemyController.TrackingTarget(playerPos);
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
