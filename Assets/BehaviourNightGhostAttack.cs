using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourNightGhostAttack : StateMachineBehaviour
{
    [SerializeField] float forceX;
    [SerializeField] float forceY;
    [SerializeField] float attackDelay;
    private BehaviourEnemyEntry entry;
    private float timer;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        entry.enemyController.superArmor = true;
        timer = attackDelay;
    }
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer < 0)
        {
            entry.rigidbody.AddForce(new Vector2(forceX * entry.groundCheck.gameObject.transform.localScale.x, forceY), ForceMode2D.Impulse);
            timer = 9999f;
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
