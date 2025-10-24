using UnityEngine;

public class BehaviourObjectMover : StateMachineBehaviour
{
    [SerializeField] private string objectMoverName;
    [SerializeField] private bool moveToTarget;
    [SerializeField] private bool moveToOrigin;
    [SerializeField] private bool setToTarget;
    [SerializeField] private bool setToOrigin;
    ObjectMover mover;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (mover == null)
        {
            GameObject objMover = GameObject.Find(objectMoverName);
            objMover.TryGetComponent(out mover);
        }
        if (moveToTarget)
        {
            mover.MoveToTarget();
        }
        if (moveToOrigin)
        {
            mover.MoveToOriginal();
        }
        if (setToTarget)
        {
            mover.SetToTarget();
        }
        if (setToOrigin)
        {
            mover.SetToOriginal();
        }
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    //override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}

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
