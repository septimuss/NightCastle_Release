using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class BehavioutGhostAttack : StateMachineBehaviour
{
    [Header("level2")]
    [SerializeField] private float readyTime1;
    [SerializeField] private string projectile1;
    [Header("level3")]
    [SerializeField] private float readyTime2;
    [SerializeField] private string projectile2;
    private BehaviourEnemyEntry entry;
    private Transform player;
    private Vector2 targetPos;
    private float timer;
    private bool noRange;
    private string projectileName;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        Debug.Log(entry.statsManager.currentLevel);
        switch (entry.statsManager.currentLevel)
        {
            case 1:
                noRange = true;
                break;
            case 2:
                timer = readyTime1;
                projectileName = projectile1;
                targetPos = entry.enemyController.enemyCombat.projectiles[0].muzzle[0].position;
                break;
            case 3:
                timer = readyTime2;
                projectileName = projectile2;
                targetPos = entry.enemyController.enemyCombat.projectiles[0].muzzle[0].position;
                break;
            case 4:
                noRange = true;
                break;
            default:
                noRange = true;
                break;
        }
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer <= 0f)
        {
            timer = 999f;
            if (entry.enemyController.sightCheck.target != null)
            {
                player = entry.enemyController.sightCheck.target.transform;
            }
            if (player != null && !noRange)
            {
                entry.enemyController.enemyCombat.SinglePositionAttack(0, projectileName, animator.transform.parent.localScale.x, targetPos);
            }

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
