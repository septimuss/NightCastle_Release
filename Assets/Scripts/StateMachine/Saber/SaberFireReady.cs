using System.Threading;
using UnityEngine;

public class SaberFireReady : StateMachineBehaviour
{
    [Header("블렉홀 효과 세팅 (스무스 선택 시 duration 필수)")]
    [SerializeField] private float forceMagnitude;
    [SerializeField] private bool smoothChange;
    [SerializeField] private float duration;
    [SerializeField] private string fxName;
    private BehaviourEnemyEntry entry;
    private bool active;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        active = true;
        if (fxName != "")
        {
            entry.enemyController.effect.PlayFX(fxName, entry.enemyController.effect.fxNode);
        }  
    }
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (active)
        {
            entry.enemyController.SetForceMagnitude(forceMagnitude);
            if (smoothChange)
            {
                entry.enemyController.FadeInBlackHole(duration);
            }
            else
            {
                entry.enemyController.ActivateBlackHole();
            }
            active = false;
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.enemyController.DeactivateBlackHole();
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
