using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourGroundEnemyTracking : StateMachineBehaviour
{
    [SerializeField] public float attackCoolTime;
    private BehaviourEnemyEntry entry;
    private float timer;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        timer = attackCoolTime;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        UpdateGroundAndBlockChecks();

        if (!entry.groundCheck.grounded)
        {
            StopMovement();
            return;
        }
        Collider2D target = entry.sightCheck.target;
        if (target == null)
        {
            animator.SetBool("tracking", false);
            return;
        }
        bool canAttack = entry.enemyController.Attackable(target.transform);

        if (timer <= 0)
        {
            HandleAttackState(animator, target.transform, canAttack);
        }
        else
        {
            timer -= Time.deltaTime;
            HandleCooldownState(target.transform, canAttack);
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        StopMovement();
    }

    private void UpdateGroundAndBlockChecks()
    {
        entry.groundCheck.GroundChecking();
        entry.blockCheck.BlockedCheck();
        entry.blockCheck.CliffCheck();
    }

    private void HandleAttackState(Animator animator, Transform targetTransform, bool canAttack)
    {
        entry.enemyController.TrackingTarget(targetTransform);

        if (canAttack)
        {
            StopMovement();
            animator.SetTrigger("attack");
        }
        else
        {
            if (ShouldStopMovement(targetTransform))
            {
                StopMovement();
            }
            else
            {
                MoveTowardsTarget();
            }
        }
    }

    private void HandleCooldownState(Transform targetTransform, bool canAttack)
    {
        if (canAttack)
        {
            StopMovement();
            return;
        }

        if (ShouldStopMovement(targetTransform))
        {
            StopMovement();
        }
        else
        {
            entry.enemyController.TrackingTarget(targetTransform);
            MoveTowardsTarget();
        }
    }

    private bool ShouldStopMovement(Transform targetTransform)
    {
        if (entry.blockCheck.blocked || entry.blockCheck.cliff)
            return true;

        float distanceX = Mathf.Abs(targetTransform.position.x - entry.enemyController.transform.position.x);
        float attackRange = entry.enemyController.enemyCombat.attackRange;
        return distanceX <= attackRange;
    }

    private void StopMovement()
    {
        entry.enemyController.ChangeVelocity(0f);
    }

    private void MoveTowardsTarget()
    {
        entry.enemyController.ChangeVelocity(2f);
    }
}