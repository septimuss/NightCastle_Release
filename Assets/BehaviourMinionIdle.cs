using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class BehaviourMinionIdle : StateMachineBehaviour
{
    [SerializeField] private float idleTime;
    [SerializeField] private int randMax; // 이 값이 크면 공격 빈도가 줄어든다.
    private EnemyController enemyController;
    private Transform playerPos;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyController == null)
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
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (BibleRuntime.Lost(enemyController)) return;
        enemyController.TrackingTarget(playerPos);
        if (timer < 0f)
        {
            timer = idleTime;
            int result = Random.Range(0, randMax);
            if (result > 0)
            {
                animator.SetTrigger("fly");
            }
            else
            {
                animator.SetTrigger("laser");
            }
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
