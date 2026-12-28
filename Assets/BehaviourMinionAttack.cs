using UnityEngine;

public class BehaviourMinionAttack : StateMachineBehaviour
{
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
        timer = 0.5f;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (BibleRuntime.Lost(enemyController)) return;
        if (timer > 0)
        {
            timer -= Time.deltaTime;
            enemyController.TrackingTarget(playerPos);
        }
        else
        {
            timer = 999f;
            float dir = enemyController.transform.localScale.x;
            enemyController.enemyCombat.HomingAttack(0, 0, playerPos, dir, dir * 5f, 0f, 5f);
        }
    }
}
