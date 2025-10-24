using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourSlimeAttack : StateMachineBehaviour
{
    [SerializeField] float forceX;
    [SerializeField] float forceY;
    private BehaviourEnemyEntry entry;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        entry.presetSwitcher.BodyColliderEnable(false);
        entry.rigidbody.AddForce(new Vector2(forceX * entry.groundCheck.gameObject.transform.localScale.x, forceY), ForceMode2D.Impulse);
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.presetSwitcher.BodyColliderEnable(true);
    }
}
