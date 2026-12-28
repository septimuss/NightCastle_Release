using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourBabyTracking : StateMachineBehaviour
{
    [SerializeField] private float random;
    [SerializeField] private float maxSpeed; // 최대 이동 속도 (가속할 경우)
    [SerializeField] private float acceleration; // 최대 가속에 필요한 시간
    [SerializeField] private bool increase; // 속도가 점차 증가할 것인지, false면 점점 감소.

    private BehaviourEnemyEntry entry;
    private Transform playerPos;
    private Vector2 movePosition;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        playerPos = GameObject.FindGameObjectWithTag("PlayerBody").GetComponent<Transform>();
        movePosition = entry.enemyController.GetRandomPositionAround(playerPos, random, random);
    }
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (BibleRuntime.Lost(entry.enemyController)) { animator.SetBool("tracking",false); return; }
        entry.enemyController.ChangeCurrentSpeed(maxSpeed, acceleration, increase);
        entry.enemyController.FlyToTarget(movePosition);

        float distanceToTarget = Vector3.Distance(animator.transform.parent.position, movePosition);
        if (distanceToTarget <= 0.1f)
        {
            animator.SetBool("tracking", false);
        }
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.enemyController.ResetCurrentSpeed();
    }
}
