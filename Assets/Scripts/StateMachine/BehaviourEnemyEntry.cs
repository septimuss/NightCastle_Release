using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourEnemyEntry : StateMachineBehaviour
{
    [HideInInspector] public BlockCheck blockCheck;
    [HideInInspector] public GroundCheck groundCheck;
    [HideInInspector] public EnemySightCheck sightCheck;
    [HideInInspector] public Rigidbody2D rigidbody;
    [HideInInspector] public EnemyController enemyController;
    [HideInInspector] public StatsManager statsManager;
    [HideInInspector] public HitboxPresetSwitcher presetSwitcher;

    [SerializeField] private bool summonFX = true;
    [SerializeField] private bool hideEnemy = false;
    [SerializeField] private bool bodyCollider = true;

    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(enemyController == null)
        {
            if(animator.transform.parent.gameObject.TryGetComponent(out EnemyController _enemyController))
            {
                enemyController = _enemyController;
            }
        }
        if (blockCheck == null)
        {
            if(animator.transform.parent.gameObject.TryGetComponent(out BlockCheck _blockCheck))
            {
                blockCheck = _blockCheck;
            }
        }
        if (groundCheck == null)
        {
            if (animator.transform.parent.gameObject.TryGetComponent(out GroundCheck _groundCheck))
            {
                groundCheck = _groundCheck;
            }
        }
        if (rigidbody == null)
        {
            if (animator.transform.parent.gameObject.TryGetComponent(out Rigidbody2D _rigidbody))
            {
                rigidbody = _rigidbody;
            }
        }
        if (statsManager == null)
        {
            if (animator.transform.parent.gameObject.TryGetComponent(out StatsManager _stats))
            {
                statsManager = _stats;
            }
        }
        if (sightCheck == null)
        {
            sightCheck = animator.GetComponentInChildren<EnemySightCheck>();
        }
        if (presetSwitcher == null)
        {
            animator.TryGetComponent(out presetSwitcher);
        }
        if (summonFX)
        {
            global::NightCastle.CommonVFX.NCGate.Entry(enemyController, animator, hideEnemy);
        }
        statsManager.IgnoreDamageSwitch(true);
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        global::NightCastle.CommonVFX.NCGate.EndEntry(animator);
        if (!hideEnemy)
        {
            statsManager.IgnoreDamageSwitch(false);
        }
        if (bodyCollider)
        {
            presetSwitcher.BodyColliderEnable(true);
        }
    }
}
