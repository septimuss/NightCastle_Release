using UnityEngine;

public class BehaviourZombieSummon : StateMachineBehaviour
{
    private BehaviourEnemyEntry entry;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    //override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.statsManager.IgnoreDamageSwitch(false);
        entry.statsManager.IgnoreHitSwitch(false);
        entry.presetSwitcher.BodyColliderEnable(true);
    }
}
