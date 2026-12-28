using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourNightGhostTeleport : StateMachineBehaviour
{
    private BehaviourEnemyEntry entry;
    private Transform playerPos;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (DataBase.Instance.playerController != null)
        {
            playerPos = DataBase.Instance.playerController.transform;
            if (!BibleRuntime.CanPerceive(entry.enemyController, playerPos)) return;
            entry.rigidbody.MovePosition(new Vector2(playerPos.position.x, playerPos.position.y + 2f));
        }
    }
}
