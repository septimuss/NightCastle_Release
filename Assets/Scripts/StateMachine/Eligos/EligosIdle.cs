using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class EligosIdle : StateMachineBehaviour
{
    [SerializeField] private float minTimer;
    [SerializeField] private float maxTimer;
    [SerializeField] private float attackRange;
    [SerializeField] private float phaseChangeValue;
    [SerializeField] private Vector2 center;
    [SerializeField] private Vector2 offsetX;
    [SerializeField] private float dashableY;
    private int rand;
    private float timer;
    private EnemySpecialMove specialMove;
    private Transform playerPos;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (specialMove == null)
        {
            animator.transform.parent.TryGetComponent(out specialMove);
        }
        if (specialMove.enemyController.sightCheck.target != null)
        {
            playerPos = specialMove.enemyController.sightCheck.target.transform;
        }
        else
        {
            playerPos = DataBase.Instance.playerController.transform;
        }
        timer = Random.Range(minTimer, maxTimer);
        rand = Random.Range(0, 2);
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(specialMove.enemyController.statsManager.stats.currentHp < specialMove.enemyController.statsManager.stats.maxHp * phaseChangeValue)
        {
            animator.SetBool("phase", true);
        }
        else
        {
            specialMove.enemyController.TrackingTarget(playerPos);
            Vector3 offset = playerPos.position - animator.transform.position;
            float sqrLen = offset.sqrMagnitude;
            if (timer < 0)
            {
                timer = maxTimer;
                if (sqrLen > attackRange * attackRange)
                {
                    Vector2 currentPlayerPos = VectorUtils.GetFurthest(animator.transform.parent.position, playerPos.position, center + offsetX, center - offsetX);
                    if (currentPlayerPos == VectorUtils.ToV2(playerPos.position))
                    {
                        animator.SetTrigger("jump");
                    }
                    else
                    {
                        rand = Random.Range(0, 2);
                        if (rand == 0)
                        {
                            animator.SetTrigger("singleThunder");
                        }
                        else
                        {
                            animator.SetTrigger("dash");
                        }
                    }

                }
                else
                {
                    rand = Random.Range(0, 2);
                    if (rand == 0)
                    {
                        animator.SetTrigger("hold");
                    }
                    else
                    {
                        animator.SetTrigger("multyThunder");
                    }
                }
            }
            else
            {
                timer -= Time.deltaTime;
            }
        }
    }

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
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
