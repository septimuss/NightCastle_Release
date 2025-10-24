using System.Threading;
using UnityEngine;

public class AngelBarrier : StateMachineBehaviour
{
    [SerializeField] private float delayTime;
    [SerializeField] private float damageRatio;
    private OrbitProjectile barrier;
    private StatsManager statsManager;
    private float timer;
    private int power;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (barrier == null)
        {
            animator.transform.TryGetComponent(out barrier);
        }
        if (statsManager == null)
        {
            animator.transform.parent.TryGetComponent(out statsManager);
        }
        power = Mathf.RoundToInt(statsManager.stats.atk * damageRatio);
        Debug.Log(power);
        timer = delayTime;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer > 0)
        {
            timer -= Time.deltaTime;
        }
        else
        {
            barrier.ActiveBarrier(power);
            timer = delayTime;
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
