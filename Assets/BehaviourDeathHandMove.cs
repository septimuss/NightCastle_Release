using UnityEngine;

public class BehaviourDeathHandMove : StateMachineBehaviour
{
    [SerializeField] private float delayTime;
    private EnemyController enemyController;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyController == null)
        {
            animator.transform.parent.TryGetComponent(out  enemyController);
        }
        enemyController.crawler.StartCrawling();
        timer = delayTime;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer < 0)
        {
            if (enemyController.sightCheck.target != null)
            {
                timer = delayTime;
                enemyController.crawler.StopCrawling();
                animator.SetTrigger("attack");
            }
        }
        else
        {
            timer -= Time.deltaTime;
        }  
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        enemyController.crawler.StopCrawling();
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
