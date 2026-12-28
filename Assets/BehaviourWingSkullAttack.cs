using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class BehaviourWingSkullAttack : StateMachineBehaviour
{
    [Header("level1")]
    [SerializeField] public float speed1;
    [Header("level2")]
    [SerializeField] public float speed2;
    [Header("level3")]
    [SerializeField] public float speed3;
    [Header("level4")]
    [SerializeField] public float speed4;

    public float cooltime;
    private float timer;
    private Transform playerPos;
    private EnemyCombat enemyCombat;
    private BehaviourEnemyEntry entry;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        timer = cooltime;
        if (enemyCombat == null)
        {
            enemyCombat = animator.GetComponent<EnemyCombat>();
        }
        if(entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (entry.sightCheck.target != null)
        {
            playerPos = entry.sightCheck.target.transform;
        }
        else
        {
            playerPos = DataBase.Instance.playerController.transform;
        }

    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (BibleRuntime.Lost(entry.enemyController)) return;
        if (timer <= 0)
        {
            switch (entry.statsManager.currentLevel)
            {
                case 1:
                    enemyCombat.RangeAttackToTarget(1, 0, playerPos, speed1);
                    break;
                case 2:
                    enemyCombat.RangeAttackToTarget(1, 0, playerPos, speed2);
                    break;
                case 3:
                    enemyCombat.HomingAttack(1, 0, playerPos, animator.transform.parent.localScale.x, speed3, speed3, speed3);
                    break;
                case 4:
                    enemyCombat.HomingAttack(1, 0, playerPos, animator.transform.parent.localScale.x, speed4, speed4, speed4);
                    break;
                default:
                    enemyCombat.HomingAttack(1, 0, playerPos, animator.transform.parent.localScale.x, speed4, speed4, speed4);
                    break;
            }

            timer = 5000f;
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
