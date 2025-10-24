using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EligosThunder : StateMachineBehaviour
{
    [Header("thunder setting")]
    [SerializeField] private bool single;
    [SerializeField] private float cooltime;
    [SerializeField] private float thunderTime;
    [SerializeField] private string fxPrefabName;
    [Header("SingleThunder")]
    [SerializeField] private string thunderPrefabName;
    [SerializeField] private string singleNextTrigger;
    [Header("MultyThunder")]
    [SerializeField] private int multyBulletId;
    [SerializeField] private string multyNextTrigger;

    private float phaseTimer;
    private float timer; 
    private EnemyController enemyController;
    private Transform playerPos;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyController == null)
        {
            animator.transform.parent.TryGetComponent(out enemyController);
        }
        if (enemyController.sightCheck.target != null)
        {
            playerPos = enemyController.sightCheck.target.transform;
        }
        else
        {
            playerPos = DataBase.Instance.playerController.transform;
        }
        phaseTimer = thunderTime;
        timer = cooltime;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(single)
        {
            if (timer <= 0)
            {
                enemyController.enemyCombat.SinglePositionAttack(0, thunderPrefabName, 0, new Vector2(playerPos.position.x, animator.transform.position.y), fxPrefabName);
                timer = cooltime;
                if (enemyController.statsManager.stats.currentHp < enemyController.statsManager.stats.maxHp * 0.5)
                {
                    animator.SetBool("phase", true);
                }
            }
            else if (phaseTimer <= 0)
            {
                animator.SetTrigger(singleNextTrigger);
            }
            else
            {
                phaseTimer -= Time.deltaTime;
                timer -= Time.deltaTime;
            }
        }
        else
        {
            if (timer <= 0)
            {
                enemyController.enemyCombat.MultyPositionAttack(multyBulletId, 0, fxPrefabName);
                timer = 100f;
            }
            else if (phaseTimer <= 0)
            {
                animator.SetTrigger(multyNextTrigger);
            }
            else
            {
                phaseTimer -= Time.deltaTime;
                timer -= Time.deltaTime;
            }
        }
    }
}
