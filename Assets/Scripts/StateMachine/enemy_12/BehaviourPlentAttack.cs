using System.Collections;
using UnityEngine;

public class BehaviourPlentAttack : StateMachineBehaviour
{
    [Header("level1")]
    [SerializeField] public float min1;
    [SerializeField] public float max1;

    [Header("level2")]
    [SerializeField] public float min2;
    [SerializeField] public float max2;

    [Header("level3")]
    [SerializeField] public float min3;
    [SerializeField] public float max3;

    [Header("level4")]
    [SerializeField] public float min4;
    [SerializeField] public float max4;

    [Header("Fallback Prefabs")]
    [SerializeField] public string spinePrefabName;
    [SerializeField] public string fxPrefabName;

    [Header("Level 1 Prefabs")]
    [SerializeField] private string level1SpinePrefabName;
    [SerializeField] private string level1FxPrefabName;

    [Header("Level 2 Prefabs")]
    [SerializeField] private string level2SpinePrefabName;
    [SerializeField] private string level2FxPrefabName;

    [Header("Level 3 Prefabs / plent_b")]
    [SerializeField] private string level3SpinePrefabName;
    [SerializeField] private string level3FxPrefabName;

    [Header("Level 4 Prefabs")]
    [SerializeField] private string level4SpinePrefabName;
    [SerializeField] private string level4FxPrefabName;

    [Header("plent_b / level3 Thorn Chain")]
    [SerializeField] private int tripleAttackCount = 3;
    [SerializeField] private float tripleAttackInterval = 0.25f;
    [SerializeField] private float triplePredictX = 1.25f;
    [SerializeField] private float tripleMaxPredictX = 2.5f;

    [Header("plent lv3~lv4 Spine Bomb")]
    [SerializeField] private string level3BombPrefabName = "spine_bomb";
    [SerializeField] private string level3BombFxPrefabName;
    [SerializeField] private string level4BombPrefabName = "spine_bomb";
    [SerializeField] private string level4BombFxPrefabName;
    [SerializeField] private int level4BombAttackCount = 3;
    [SerializeField] private float level4BombAttackInterval = 0.25f;
    [SerializeField] private float level4BombPredictX = 1.25f;
    [SerializeField] private float level4BombMaxPredictX = 2.5f;
    [SerializeField] private float bombSpawnYOffset = 0f;

    private float timer;
    private BehaviourEnemyEntry entry;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }

        timer = 1f;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry.sightCheck.target != null)
        {
            Transform target = entry.sightCheck.target.transform;
            entry.enemyController.TrackingTarget(target);

            if (timer <= 0f)
            {
                if (entry.statsManager.currentLevel == 2)
                {
                    FireTripleThornChain(animator, target);
                }
                else if (entry.statsManager.currentLevel == 3)
                {
                    FireSingleSpineBomb(animator, target.position.x);
                }
                else if (entry.statsManager.currentLevel >= 4)
                {
                    FireSpineBombChain(animator, target);
                }
                else
                {
                    FireSingleSpine(animator, target.position.x);
                }

                timer = GetRandomAttackInterval();
            }
            else
            {
                timer -= Time.deltaTime;
            }
        }
        else
        {
            animator.SetBool("wakeup", false);
            animator.SetBool("attack", false);
        }
    }

    private float GetRandomAttackInterval()
    {
        switch (entry.statsManager.currentLevel)
        {
            case 1:
                return Random.Range(min1, max1);

            case 2:
                return Random.Range(min2, max2);

            case 3:
                return Random.Range(min3, max3);

            case 4:
                return Random.Range(min4, max4);

            default:
                return Random.Range(min1, max1);
        }
    }

    private string GetSpinePrefabName()
    {
        string prefabName = null;

        switch (entry.statsManager.currentLevel)
        {
            case 1:
                prefabName = level1SpinePrefabName;
                break;

            case 2:
                prefabName = level2SpinePrefabName;
                break;

            case 3:
                prefabName = level3SpinePrefabName;
                break;

            case 4:
                prefabName = level4SpinePrefabName;
                break;
            default:
                prefabName = level4SpinePrefabName;
                break;
        }

        if (string.IsNullOrEmpty(prefabName))
        {
            prefabName = spinePrefabName;
        }

        return prefabName;
    }

    private string GetFxPrefabName()
    {
        string prefabName = null;

        switch (entry.statsManager.currentLevel)
        {
            case 1:
                prefabName = level1FxPrefabName;
                break;

            case 2:
                prefabName = level2FxPrefabName;
                break;

            case 3:
                prefabName = level3FxPrefabName;
                break;

            case 4:
                prefabName = level4FxPrefabName;
                break;
            default:
                prefabName = level4FxPrefabName;
                break;
        }

        if (string.IsNullOrEmpty(prefabName))
        {
            prefabName = fxPrefabName;
        }

        return prefabName;
    }

    private string GetBombPrefabName()
    {
        string prefabName = null;

        switch (entry.statsManager.currentLevel)
        {
            case 3:
                prefabName = level3BombPrefabName;
                break;

            case 4:
                prefabName = level4BombPrefabName;
                break;
            default:
                prefabName = level4BombPrefabName;
                break;
        }

        if (string.IsNullOrEmpty(prefabName))
        {
            prefabName = GetSpinePrefabName();
        }

        return prefabName;
    }

    private string GetBombFxPrefabName()
    {
        string prefabName = null;

        switch (entry.statsManager.currentLevel)
        {
            case 3:
                prefabName = level3BombFxPrefabName;
                break;

            case 4:
                prefabName = level4BombFxPrefabName;
                break;
            default:
                prefabName = level4BombFxPrefabName;
                break;
        }

        if (string.IsNullOrEmpty(prefabName))
        {
            prefabName = GetFxPrefabName();
        }

        return prefabName;
    }

    private void FireSingleSpine(Animator animator, float xPosition)
    {
        string spineName = GetSpinePrefabName();
        string fxName = GetFxPrefabName();

        if (string.IsNullOrEmpty(spineName))
        {
            return;
        }

        entry.enemyController.enemyCombat.SinglePositionAttack(
            0,
            spineName,
            0,
            new Vector2(xPosition, animator.transform.position.y),
            fxName
        );
    }

    private void FireTripleThornChain(Animator animator, Transform target)
    {
        Vector2 targetVelocity = GetTargetVelocity(target);
        float direction = GetPredictDirection(target, targetVelocity);
        float baseX = target.position.x;

        int count = Mathf.Max(1, tripleAttackCount);

        for (int i = 0; i < count; i++)
        {
            float delay = tripleAttackInterval * i;
            float predictDistance = Mathf.Min(triplePredictX * i, tripleMaxPredictX);
            float xPosition = baseX + direction * predictDistance;

            FireDelayedSpine(animator, xPosition, delay);
        }
    }

    private void FireSingleSpineBomb(Animator animator, float xPosition)
    {
        string bombName = GetBombPrefabName();
        string fxName = GetBombFxPrefabName();

        if (string.IsNullOrEmpty(bombName))
        {
            return;
        }

        entry.enemyController.enemyCombat.SinglePositionAttack(
            0,
            bombName,
            0,
            new Vector2(xPosition, animator.transform.position.y + bombSpawnYOffset),
            fxName
        );
    }

    private void FireSpineBombChain(Animator animator, Transform target)
    {
        Vector2 targetVelocity = GetTargetVelocity(target);
        float direction = GetPredictDirection(target, targetVelocity);
        float baseX = target.position.x;
        int count = Mathf.Max(1, level4BombAttackCount);

        for (int i = 0; i < count; i++)
        {
            float delay = level4BombAttackInterval * i;
            float predictDistance = Mathf.Min(level4BombPredictX * i, level4BombMaxPredictX);
            float xPosition = baseX + direction * predictDistance;

            FireDelayedSpineBomb(animator, xPosition, delay);
        }
    }

    private Vector2 GetTargetVelocity(Transform target)
    {
        if (target.TryGetComponent(out Rigidbody2D rb))
        {
            return rb.linearVelocity;
        }

        return Vector2.zero;
    }

    private float GetPredictDirection(Transform target, Vector2 targetVelocity)
    {
        if (Mathf.Abs(targetVelocity.x) > 0.05f)
        {
            return Mathf.Sign(targetVelocity.x);
        }

        float directionFromPlent = Mathf.Sign(target.position.x - entry.enemyController.transform.position.x);

        if (Mathf.Approximately(directionFromPlent, 0f))
        {
            return entry.enemyController.transform.localScale.x;
        }

        return directionFromPlent;
    }

    private void FireDelayedSpine(Animator animator, float xPosition, float delay)
    {
        if (delay <= 0f)
        {
            FireSingleSpine(animator, xPosition);
            return;
        }

        entry.enemyController.StartCoroutine(CoFireDelayedSpine(animator, xPosition, delay));
    }

    private IEnumerator CoFireDelayedSpine(Animator animator, float xPosition, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (entry == null)
        {
            yield break;
        }

        if (entry.enemyController == null)
        {
            yield break;
        }

        if (entry.sightCheck == null || entry.sightCheck.target == null)
        {
            yield break;
        }

        FireSingleSpine(animator, xPosition);
    }

    private void FireDelayedSpineBomb(Animator animator, float xPosition, float delay)
    {
        if (delay <= 0f)
        {
            FireSingleSpineBomb(animator, xPosition);
            return;
        }

        entry.enemyController.StartCoroutine(CoFireDelayedSpineBomb(animator, xPosition, delay));
    }

    private IEnumerator CoFireDelayedSpineBomb(Animator animator, float xPosition, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (entry == null)
        {
            yield break;
        }

        if (entry.enemyController == null)
        {
            yield break;
        }

        if (entry.sightCheck == null || entry.sightCheck.target == null)
        {
            yield break;
        }

        FireSingleSpineBomb(animator, xPosition);
    }
}
