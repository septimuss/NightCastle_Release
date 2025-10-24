using UnityEngine;

public class SaberIdle : StateMachineBehaviour
{
    public float minTimer;
    public float maxTimer;
    public float attackRange;
    private int rand;
    private Transform playerPos;
    private BehaviourEnemyEntry entry;
    private float timer;
    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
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
        entry.rigidbody.linearVelocity = new Vector2(0f, 0f);
        Vector3 offset = playerPos.position - animator.transform.parent.position;
        float sqrLen = offset.sqrMagnitude;
        if (timer <= 0)
        {
            if (sqrLen < attackRange * attackRange)
            {
                rand = Random.Range(0, 4);
                if (entry.statsManager.stats.currentHp < entry.statsManager.stats.maxHp * 0.5)
                {
                    animator.SetTrigger("jump");
                }
                else
                {
                    if (rand <= 1)
                    {
                        animator.SetTrigger("firebomb");
                    }
                    else
                    {
                        animator.SetTrigger("melee");
                    }
                }
            }
            else
            {
                rand = Random.Range(0, 4);
                if (entry.statsManager.stats.currentHp < entry.statsManager.stats.maxHp * 0.5)
                {
                    animator.SetTrigger("jump");
                }
                else
                {
                    if (rand <= 1)
                    {
                        animator.SetTrigger("dash");
                    }
                    else
                    {
                        animator.SetTrigger("firewave");
                    }
                }

            }
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
