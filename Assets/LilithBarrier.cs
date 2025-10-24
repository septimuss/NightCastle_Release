using System.Threading;
using UnityEngine;

public class LilithBarrier : StateMachineBehaviour
{
    private EnemyController enemyController;
    private FXManager fXManager;
    private float timer;
    [SerializeField] private bool useIgnoreDamage;
    [SerializeField] private string barrierName;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (fXManager == null)
        {
            animator.TryGetComponent(out fXManager);
        }
        if (enemyController == null)
        {
            animator.transform.parent.TryGetComponent(out enemyController);
        }
        timer = 1f;
        fXManager.PlayFX(barrierName, animator.transform.position, false, inheritFacingX:true);
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer <= 0 && useIgnoreDamage)
        {
            enemyController.statsManager.IgnoreDamageSwitch(true);
            timer = 99f;
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    //override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}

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
