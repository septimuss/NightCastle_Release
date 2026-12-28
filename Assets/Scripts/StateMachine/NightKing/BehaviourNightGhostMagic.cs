using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourNightGhostMagic : StateMachineBehaviour
{
    [Header("SingleThunder")]
    [SerializeField] private float cooltime;
    [SerializeField] private string thunderPrefabName;

    private float timer;
    private Transform playerPos;
    private EnemyCombat combat;
    private BehaviourEnemyEntry entry;
    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (combat == null && animator.TryGetComponent(out EnemyCombat _combat))
        {
            combat = _combat;
        }
        timer = cooltime;
        playerPos = DataBase.Instance.playerController.transform;
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (!playerPos || !BibleRuntime.CanPerceive(entry.enemyController, playerPos)) return;
        if (timer <= 0)
        {
            combat.SinglePositionAttack(0, thunderPrefabName, 0, playerPos.position, "Fx_Pre_Thunder");
            timer = 1000f;
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
