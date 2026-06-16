using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourArcherDash : StateMachineBehaviour
{
    [SerializeField] private float dashTime;
    [SerializeField] private string attack = "attack";
    [SerializeField] private string SFXName;

    [Header("Forward Ground Fail")]
    [SerializeField] private bool turnAroundOnForwardGroundFail = false;

    private BehaviourEnemyEntry entry;
    private SoundController soundController;
    private FXManager effect;
    private float timer;
    private bool cliffcheck;
    private bool blockcheck;
    private bool turnedAroundByForwardGroundFail;


    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (soundController == null)
        {
            animator.TryGetComponent(out soundController);
        }
        if (animator.TryGetComponent(out FXManager _effect))
        {
            effect = _effect;
        }
        RefreshDashFXDirection();
        soundController.PlaySFX(SFXName);
        entry.presetSwitcher.BodyColliderEnable(false);
        entry.statsManager.IgnoreHitSwitch(true);
        timer = dashTime;
        cliffcheck = true;
        blockcheck = true;
        turnedAroundByForwardGroundFail = false;
    }


    private void RefreshDashFXDirection()
    {
        if (effect == null || entry == null || entry.enemyController == null)
        {
            return;
        }

        effect.DashFX(true, entry.enemyController.transform.localScale.x);
    }

    private void TurnAroundDuringDash()
    {
        entry.enemyController.Rotation();
        RefreshDashFXDirection();
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.groundCheck.GroundChecking();
        if (entry.groundCheck.grounded)
        {
            if (timer <= 0)
            {
                if (entry.sightCheck.target != null)
                {
                    entry.enemyController.TrackingTarget(entry.sightCheck.target.transform);
                    if (entry.enemyController.Attackable(entry.sightCheck.target.transform))
                    {
                        animator.SetTrigger(attack);
                    }
                    else
                    {
                        animator.SetTrigger("idle");
                    }
                }
                else
                {
                    animator.SetTrigger("idle");
                }
            }
            else
            {
                timer -= Time.deltaTime;
                if (cliffcheck)
                {
                    entry.blockCheck.CliffCheck();
                    if (entry.blockCheck.cliff)
                    {
                        if (turnAroundOnForwardGroundFail && !turnedAroundByForwardGroundFail)
                        {
                            turnedAroundByForwardGroundFail = true;
                            TurnAroundDuringDash();
                            entry.enemyController.ChangeVelocity(1f);
                        }
                        else
                        {
                            cliffcheck = false;
                            entry.enemyController.ChangeVelocity(0f);
                        }
                    }
                    else
                    {
                        if (blockcheck)
                        {
                            entry.blockCheck.BlockedCheck();
                            if (entry.blockCheck.blocked)
                            {
                                blockcheck = false;
                                TurnAroundDuringDash();
                            }
                            else
                            {
                                entry.enemyController.ChangeVelocity(1f);
                            }
                        }
                    }
                }

            }
        }
        else
        {
            animator.SetTrigger("idle");
        }
    }

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.statsManager.IgnoreHitSwitch(false);
        entry.presetSwitcher.BodyColliderEnable(true);
        if (effect != null)
        {
            effect.DashFX(false, 0f);
        }
        entry.enemyController.ChangeVelocity(0f);
    }
}
