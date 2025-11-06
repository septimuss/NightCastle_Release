using UnityEngine;

public class AngelIdle : StateMachineBehaviour
{

    [SerializeField] public float minTimer;
    [SerializeField] public float maxTimer;
    [SerializeField] public float attackRange;
    [SerializeField] public float darkRange;
    [SerializeField] private float limitRightX;
    [SerializeField] private float limitLeftX;
    [SerializeField] private float HPRatio;
    private Transform playerPos;
    private BehaviourEnemyEntry entry;
    private int rand;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (entry.sightCheck.target != null)
        {
            playerPos = entry.sightCheck.target.transform;
        }
        else
        {
            playerPos = GameObject.FindGameObjectWithTag("PlayerBody").GetComponent<Transform>();
        }
        timer = Random.Range(minTimer, maxTimer);
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (playerPos != null)
        {
            entry.enemyController.TrackingTarget(playerPos);
        }
        if(entry.statsManager.stats.currentHp < entry.statsManager.stats.maxHp * HPRatio)
        {
            animator.SetTrigger("phase");
        }
        if (timer <= 0)
        {
            timer = maxTimer;
            Vector3 offset = playerPos.position - animator.transform.position;
            float sqrLen = offset.sqrMagnitude;
            float xLen = Mathf.Abs(playerPos.position.x - animator.transform.position.x);
            if (animator.transform.parent.position.x > limitRightX || animator.transform.parent.position.x < limitLeftX)
            {
                animator.SetTrigger("move");
                return;
            }
            if (sqrLen < attackRange * attackRange)
            {
                rand = Random.Range(0, 2);
                if (rand == 0)
                {
                    animator.SetTrigger("move");
                }
                else
                {
                    animator.SetTrigger("evade");
                }
            }
            else
            {
                if (xLen <= darkRange)
                {
                    animator.SetTrigger("darkray");
                }
                rand = Random.Range(0, 4);
                if (rand == 0)
                {
                    animator.SetTrigger("move");
                }
                else if (rand == 1)
                {
                    animator.SetTrigger("bowReady");
                }
                else if (rand == 2)
                {
                    animator.SetTrigger("evade");
                }
                else
                {
                    animator.SetTrigger("special");
                }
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
