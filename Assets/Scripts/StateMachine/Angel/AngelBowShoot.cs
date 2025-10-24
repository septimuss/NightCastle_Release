using UnityEngine;

public class AngelBowShoot : StateMachineBehaviour
{
    [SerializeField] private float delayTime;
    [SerializeField] private float arrowSpeed;
    [SerializeField] private string nextTrigger;
    private EnemyController enemyController;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyController == null)
        {
            animator.transform.parent.TryGetComponent(out enemyController);
        }
        enemyController.enemyCombat.RangeAttackToTarget(0, 0, enemyController.sightCheck.target.transform, arrowSpeed);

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
            var range = animator.GetBehaviour<AngelRange>();
            if (range.currentArrowCount == range.attackCount)
            {
                range.currentArrowCount = 0;
                enemyController.ResetRotation();
                animator.SetTrigger(nextTrigger);
            }
            else
            {
                animator.SetTrigger("bowReady");
            }
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        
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
