using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AngelRange : StateMachineBehaviour
{
    [SerializeField] private float delayTime;
    [SerializeField] private float rotationSpeed;
    [SerializeField] private string nextTrigger;
    [SerializeField] public int attackCount;
    [System.NonSerialized] public int currentArrowCount; // 런타임용(에디터 표시 불필요)

    private float timer;

    private EnemyController enemyController;
    private Transform playerPos;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(enemyController == null)
        {
            animator.transform.parent.TryGetComponent(out enemyController);
        }
        if (enemyController.sightCheck.target != null)
        {
            playerPos = enemyController.sightCheck.target.transform;
        }
        else
        {
            playerPos = GameObject.FindGameObjectWithTag("PlayerBody").GetComponent<Transform>();
        }
        timer = delayTime * 0.5f;
        // laser랑 로테이션 설정이 다르기 때문
        enemyController.instantRotation = false;
        enemyController.rotationSpeed = rotationSpeed;
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer < 0)
        {
            currentArrowCount++;
            enemyController.instantRotation = true;
            animator.SetTrigger(nextTrigger);
        }
        else
        {
            enemyController.TrackingTarget(playerPos);
            enemyController.RotateToTarget();
            timer -= Time.deltaTime;
        }
    }
}
