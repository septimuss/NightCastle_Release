using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class BehaviourIgnoreDamage : StateMachineBehaviour
{
    public bool level1 = true;
    public bool level2 = true;
    public bool level3 = true;
    public bool level4 = true;
    public bool level5 = true;
    public bool level6 = true;
    private StatsManager stats;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(animator.transform.parent.TryGetComponent(out StatsManager _stats))
        {
            stats = _stats;
        }
        switch (stats.currentLevel)
        {
            case 1:
                if (level1)
                {
                    stats.IgnoreDamageSwitch(true);
                }
                break;
            case 2:
                if (level2)
                {
                    stats.IgnoreDamageSwitch(true);
                }
                break;
            case 3:
                if (level3)
                {
                    stats.IgnoreDamageSwitch(true);
                }
                break;
            case 4:
                if (level4)
                {
                    stats.IgnoreDamageSwitch(true);
                }
                break;
            case 5:
                if (level5)
                {
                    stats.IgnoreDamageSwitch(true);
                }
                break;
            case 6:
                if (level6)
                {
                    stats.IgnoreDamageSwitch(true);
                }
                break;
        }

    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        stats.IgnoreDamageSwitch(false);
    }

    // OnStateMove is called right after Animator.OnAnimatorMove()
    //override public void OnStateMove(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that processes and affects root motion
    //}

    // OnStateIK is called right after Animator.OnAnimatorIK()
    //override public void OnStateIK(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that sets up animation IK (inverse kinematics)
    //}
}
