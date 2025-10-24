using UnityEngine;

public class behaviourBodyCollider : StateMachineBehaviour
{
    [SerializeField] private bool onEnter = true;
    [SerializeField] private bool onExit = false;
    private HitboxPresetSwitcher presetSwitcher;
    private float timer = 0.1f;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (presetSwitcher == null)
        {
            animator.TryGetComponent(out presetSwitcher);
        }
    }
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(timer <= 0)
        {
            timer = 999f;
            presetSwitcher.BodyColliderEnable(onEnter);
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        presetSwitcher.BodyColliderEnable(onExit);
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
