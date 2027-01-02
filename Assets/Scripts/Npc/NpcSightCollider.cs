using System.Collections.Generic;
using UnityEngine;

public class NpcSightCollider : MonoBehaviour
{
    private NpcController controller;
    private readonly List<Collider2D> enemiesInSight = new List<Collider2D>();

    private void Awake()
    {
        controller = GetComponentInParent<NpcController>();
    }

    private void OnDisable()
    {
        ClearDetectedTargets();
    }

    private void FixedUpdate()
    {
        if (controller == null) return;
        RefreshTarget();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsValidEnemy(collision)) return;
        if (!enemiesInSight.Contains(collision))
        {
            enemiesInSight.Add(collision);
        }
        RefreshTarget();
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (!IsValidEnemy(collision)) return;
        if (!enemiesInSight.Contains(collision))
        {
            enemiesInSight.Add(collision);
        }
        RefreshTarget();
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision != null)
        {
            enemiesInSight.Remove(collision);
        }
        RefreshTarget();
    }

    public void ClearDetectedTargets()
    {
        enemiesInSight.Clear();
        if (controller != null)
        {
            controller.target = null;
        }
    }

    public Collider2D RefreshTarget()
    {
        if (controller == null)
        {
            controller = GetComponentInParent<NpcController>();
            if (controller == null) return null;
        }

        Collider2D nearest = null;
        float nearestDistX = float.MaxValue;
        float selfX = controller.transform.position.x;

        for (int i = enemiesInSight.Count - 1; i >= 0; i--)
        {
            Collider2D candidate = enemiesInSight[i];
            if (!IsValidEnemy(candidate))
            {
                enemiesInSight.RemoveAt(i);
                continue;
            }

            float distX = Mathf.Abs(candidate.transform.position.x - selfX);
            if (distX < nearestDistX)
            {
                nearestDistX = distX;
                nearest = candidate;
            }
        }

        controller.target = nearest;
        return nearest;
    }

    public static bool IsValidEnemy(Collider2D col)
    {
        if (col == null || !col.enabled || !col.gameObject.activeInHierarchy || !col.CompareTag("Enemy"))
        {
            return false;
        }

        StatsManager enemyStats = col.GetComponent<StatsManager>();
        if (enemyStats == null)
        {
            enemyStats = col.GetComponentInParent<StatsManager>();
        }

        if (enemyStats != null && enemyStats.stats.currentHp <= 0)
        {
            return false;
        }

        return true;
    }
}
