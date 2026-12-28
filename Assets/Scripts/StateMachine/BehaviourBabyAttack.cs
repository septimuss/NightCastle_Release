using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourBabyAttack : StateMachineBehaviour
{
    [SerializeField] private float maxSpeed ; // 최대 이동 속도 (가속할 경우)
    [SerializeField] private float acceleration;  // 최대 가속에 필요한 시간
    [SerializeField] private bool increase; // 속도가 점차 증가할 것인지, false면 점점 감소.
    [SerializeField] private float angle; // 추적 각도. 값이 크면 유도성능이 높아진다.
    private BehaviourEnemyEntry entry;
    private Transform playerPos;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        playerPos = DataBase.Instance.playerController.transform;
        entry.presetSwitcher.BodyColliderEnable(false);
    }
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (BibleRuntime.Lost(entry.enemyController)) return;
        entry.enemyController.ChangeCurrentSpeed(maxSpeed, acceleration, increase);
        entry.enemyController.HomingToTarget(playerPos, angle);
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.enemyController.ResetCurrentSpeed();
    }
}
