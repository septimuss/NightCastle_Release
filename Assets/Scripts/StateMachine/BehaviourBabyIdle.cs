using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourBabyIdle : StateMachineBehaviour
{
    [SerializeField] private float idleTime;
    [SerializeField] private int randMax; // 이 값이 크면 자폭 빈도가 줄어든다.
    private BehaviourEnemyEntry entry;
    private float timer;
    private Transform playerPos;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        timer = idleTime;
    }
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (BibleRuntime.Lost(entry.enemyController)) return;
        if (entry.sightCheck.target)
        {
            Transform target = entry.sightCheck.target.transform;
            entry.enemyController.TrackingTarget(target);
            if (timer < 0f)
            {
                int result = Random.Range(0, randMax);
                if (result > 0)
                {
                    animator.SetBool("tracking", true);
                }
                else if (result == 0)
                {
                    animator.SetTrigger("attack");
                }
                else
                {
                    timer = idleTime;
                }
            }
            else
            {
                timer -= Time.deltaTime;
            }
        }
        else
        {
            playerPos = GameObject.FindGameObjectWithTag("PlayerBody").GetComponent<Transform>();
            entry.enemyController.FlyToTarget(playerPos.position);
        }
    }
}
