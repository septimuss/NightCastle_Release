using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AssassinRange : StateMachineBehaviour
{
    [SerializeField] private int bulletId;
    [SerializeField] private float readyTime;
    [SerializeField] private bool useRandom;
    [Header ("발사체 쏘는 방향")]
    [SerializeField] private bool straight;
    [SerializeField] private bool top;
    [SerializeField] private bool down;
    private float timer;
    private EnemyCombat combat;
    private BehaviourEnemyEntry entry;
    private Transform playerPos;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (animator.TryGetComponent(out EnemyCombat _combat))
        {
            combat = _combat;
        }
        if (useRandom)
        {
            bulletId = Random.Range(0, 4);
        }
        if (entry.sightCheck.target != null)
        {
            playerPos = entry.sightCheck.target.transform;
        }
        timer = readyTime;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (playerPos != null && timer > 0)
        {
            entry.enemyController.TrackingTarget(playerPos);
        }
        if (timer <= 0)
        {
            if (straight)
            {
                combat.RangeAttack(bulletId, 0, animator.transform.parent.localScale.x, 10f, 0f);
            }
            if (top)
            {
                combat.RangeAttack(bulletId, 0, animator.transform.parent.localScale.x, 10f, 10f);
            }
            if (down)
            {
                combat.RangeAttack(bulletId, 0, animator.transform.parent.localScale.x, 10f, -10f);
            }
            timer = stateInfo.length;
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
