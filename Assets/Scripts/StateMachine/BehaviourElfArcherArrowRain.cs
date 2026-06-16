using UnityEngine;

public class BehaviourElfArcherArrowRain : StateMachineBehaviour
{
    [Header("Triggers")]
    [SerializeField] private string dashTrigger = "dash";
    [SerializeField] private string idleTrigger = "idle";

    [Header("Distance Check After Arrow Rain")]
    [SerializeField] private float dashDistance;

    [Header("Arrow Rain Timing")]
    [Tooltip("Arrow Rain 공격이 실제로 발생할 애니메이션 normalized time입니다. 0.5면 애니메이션 중간에 발동합니다.")]
    [SerializeField] private float attackNormalizedTime = 0.5f;
    [Tooltip("Arrow Rain 이후 dash 또는 idle로 분기할 애니메이션 normalized time입니다.")]
    [SerializeField] private float transitionNormalizedTime = 0.95f;

    [Header("Fallback Arrow Rain Prefabs")]
    [SerializeField] private string arrowRainPrefabName;
    [SerializeField] private string arrowRainFxPrefabName;

    [Header("Level 3 Arrow Rain Prefabs")]
    [SerializeField] private string level3ArrowRainPrefabName;
    [SerializeField] private string level3ArrowRainFxPrefabName;

    [Header("Level 4 Arrow Rain Prefabs")]
    [SerializeField] private string level4ArrowRainPrefabName;
    [SerializeField] private string level4ArrowRainFxPrefabName;

    [Header("Arrow Rain Position")]
    [SerializeField] private Vector2 targetOffset = new Vector2(0f, 0.5f);

    private BehaviourEnemyEntry entry;
    private EnemyCombat enemyCombat;
    private bool fired;
    private bool transitionRequested;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        CacheReferences(animator);
        fired = false;
        transitionRequested = false;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null || entry.sightCheck == null || entry.sightCheck.target == null)
        {
            RequestIdle(animator);
            return;
        }

        entry.groundCheck.GroundChecking();
        if (!entry.groundCheck.grounded)
        {
            RequestIdle(animator);
            return;
        }

        Transform target = entry.sightCheck.target.transform;
        entry.enemyController.TrackingTarget(target);

        if (!fired && stateInfo.normalizedTime >= attackNormalizedTime)
        {
            FireArrowRain(target);
            fired = true;
        }

        if (fired && !transitionRequested && stateInfo.normalizedTime >= transitionNormalizedTime)
        {
            RequestNextState(animator, target);
        }
    }

    private void CacheReferences(Animator animator)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }

        if (enemyCombat == null)
        {
            enemyCombat = animator.GetComponent<EnemyCombat>();
        }

        if (enemyCombat == null && entry != null && entry.enemyController != null)
        {
            enemyCombat = entry.enemyController.enemyCombat;
        }
    }

    private void FireArrowRain(Transform target)
    {
        if (enemyCombat == null || target == null)
        {
            return;
        }

        string prefabName = GetArrowRainPrefabName();
        if (string.IsNullOrEmpty(prefabName))
        {
            return;
        }

        string fxName = GetArrowRainFxPrefabName();
        if (string.IsNullOrEmpty(fxName))
        {
            fxName = null;
        }

        Vector2 attackPosition = (Vector2)target.position + targetOffset;
        enemyCombat.SinglePositionAttack(0, prefabName, 0f, attackPosition, fxName);
    }

    private void RequestNextState(Animator animator, Transform target)
    {
        transitionRequested = true;

        if (target != null && entry.enemyController.DistanceCheck(target, dashDistance))
        {
            animator.SetTrigger(dashTrigger);
        }
        else
        {
            animator.SetTrigger(idleTrigger);
        }
    }

    private void RequestIdle(Animator animator)
    {
        if (transitionRequested)
        {
            return;
        }

        transitionRequested = true;
        animator.SetTrigger(idleTrigger);
    }

    private string GetArrowRainPrefabName()
    {
        if (entry == null || entry.statsManager == null)
        {
            return arrowRainPrefabName;
        }

        switch (entry.statsManager.currentLevel)
        {
            case 3:
                return string.IsNullOrEmpty(level3ArrowRainPrefabName) ? arrowRainPrefabName : level3ArrowRainPrefabName;

            case 4:
                return string.IsNullOrEmpty(level4ArrowRainPrefabName) ? arrowRainPrefabName : level4ArrowRainPrefabName;

            default:
                return arrowRainPrefabName;
        }
    }

    private string GetArrowRainFxPrefabName()
    {
        if (entry == null || entry.statsManager == null)
        {
            return arrowRainFxPrefabName;
        }

        switch (entry.statsManager.currentLevel)
        {
            case 3:
                return string.IsNullOrEmpty(level3ArrowRainFxPrefabName) ? arrowRainFxPrefabName : level3ArrowRainFxPrefabName;

            case 4:
                return string.IsNullOrEmpty(level4ArrowRainFxPrefabName) ? arrowRainFxPrefabName : level4ArrowRainFxPrefabName;

            default:
                return arrowRainFxPrefabName;
        }
    }
}
