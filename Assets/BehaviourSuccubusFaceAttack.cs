using UnityEngine;

public class BehaviourSuccubusFaceAttack : StateMachineBehaviour
{
    private EnemyController enemyController;
    [SerializeField] private float delayTime;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyController == null)
        {
            animator.transform.parent.TryGetComponent(out enemyController);
        }
        timer = delayTime;

    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(timer < 0)
        {
            enemyController.enemyCombat.Laser(false, enemyController.statsManager.stats.atk);
            timer = 9999f;
            animator.SetTrigger("shoot");
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
