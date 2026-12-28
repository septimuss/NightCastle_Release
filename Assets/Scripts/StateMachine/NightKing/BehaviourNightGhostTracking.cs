using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourNightGhostTracking : StateMachineBehaviour
{
    [SerializeField] public float attackCoolTime;
    [SerializeField] private float magicRange;
    [SerializeField] private float specialRange;
    private BehaviourEnemyEntry entry;
    private Transform playerPos;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        timer = attackCoolTime;
        playerPos = DataBase.Instance.playerController.transform;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry.sightCheck.target != null)
        {
            Vector3 offset = entry.sightCheck.target.transform.position - animator.transform.position;
            float sqrLen = offset.sqrMagnitude;
            Transform target = entry.sightCheck.target.transform;
            entry.enemyController.TrackingTarget(target);
            if(timer <= 0)
            {
                entry.enemyController.CoFlyStop();
                if (sqrLen > entry.enemyController.attackRange * entry.enemyController.attackRange && sqrLen < magicRange * magicRange)
                {
                    entry.enemyController.FlyToTartgetAddForce(target);
                    timer = attackCoolTime;
                }
                else if (entry.enemyController.Attackable(target))
                {
                    animator.SetTrigger("attack");
                }
                else if (sqrLen > magicRange * magicRange && sqrLen < specialRange * specialRange)
                {
                    animator.SetTrigger("magic");
                }
                else if (sqrLen > specialRange * specialRange && timer <= 0)
                {
                    animator.SetTrigger("teleport");
                }

            }
            else
            {
                timer -= Time.deltaTime;
            }
        }
        else
        {
            animator.SetBool("tracking", false);
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animator.SetBool("tracking", false);
    }
}
