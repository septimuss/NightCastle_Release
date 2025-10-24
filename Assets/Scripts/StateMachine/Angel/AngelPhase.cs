using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AngelPhase : StateMachineBehaviour
{
    public float cooltime;
    public float speed;
    public Vector2 center;
    private float timer;
    private BehaviourEnemyEntry entry;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        timer = cooltime;
    }
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.rigidbody.position = Vector2.MoveTowards(animator.transform.parent.position, center, speed);
        if (Vector2.Distance(animator.transform.parent.position, center) < 0.1f) 
        {
            animator.gameObject.transform.position = center;
            if (timer <= 0)
            {
                animator.transform.parent.localScale = new Vector2(-1f, 1f);
                animator.SetTrigger("special");
            }
            else
            {
                timer -= Time.deltaTime;
            }
        }
    }
}

