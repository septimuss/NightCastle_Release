using System.Threading;
using UnityEngine;

public class BehaviourEnemyClear : StateMachineBehaviour
{
    private BehaviourEnemyEntry entry;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        timer = stateInfo.length;
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer <= 0)
        {
            timer = 10f;
            entry.enemyController.Dead(false, false);
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
