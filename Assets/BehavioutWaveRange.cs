using UnityEngine;

public class BehavioutWaveRange : StateMachineBehaviour
{
    [SerializeField] private int bulletId = 1;
    [Header("Normal Setting")]
    [SerializeField] private float cooltime_normal;
    [SerializeField] private float velocityX_normal;
    [SerializeField] private float velocityY_normal;
    [Header("Wave Setting")]
    [SerializeField] private float cooltime_wave;
    [SerializeField] private float velocityX_wave;
    [SerializeField] private float velocityY_wave;

    private float timer;
    private EnemyController enemyController;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyController == null)
        {
            animator.transform.parent.TryGetComponent(out enemyController);
        }
        if (enemyController.sightCheck.npcPriority)
        {
            timer = cooltime_wave;
        }
        else
        {
            timer = cooltime_normal;
        }
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer <= 0)
        {
            if (enemyController.sightCheck.npcPriority)
            {
                enemyController.enemyCombat.RangeAttack(bulletId, 0, animator.transform.parent.localScale.x, velocityX_wave, velocityY_wave);
            }
            else
            {
                enemyController.enemyCombat.RangeAttack(bulletId, 0, animator.transform.parent.localScale.x, velocityX_normal, velocityY_normal);
            }
            timer = 5000f;
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
