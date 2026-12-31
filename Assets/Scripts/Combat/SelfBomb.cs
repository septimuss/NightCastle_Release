using UnityEngine;

public class SelfBomb : MonoBehaviour
{
    private EnemyController enemyController;

    [SerializeField] private bool playDeathFX;
    [SerializeField] private bool drop;
    [SerializeField] private string selfbombName;
    [SerializeField] private Transform bombPos;
    [SerializeField] private Collider2D selfBombCollider;

    private bool hasFired = false;

    private void Awake()
    {
        if (transform.parent != null && transform.parent.TryGetComponent(out EnemyController _controller))
            enemyController = _controller;

        // 혹시 모를 누락 대비
        if (enemyController == null)
            enemyController = GetComponentInParent<EnemyController>();
    }

    private void OnEnable()
    {
        hasFired = false;
        if (enemyController != null)
        {
            // 중복 제거 후 구독(아이도믹)
            enemyController.OnDeadEvent -= FireSelfBomb;
            enemyController.OnDeadEvent += FireSelfBomb;
        }
    }

    private void OnDisable()
    {
        if (enemyController != null)
            enemyController.OnDeadEvent -= FireSelfBomb;
    }

    private void OnDestroy()
    {
        if (enemyController != null)
            enemyController.OnDeadEvent -= FireSelfBomb;
    }

    private void FireSelfBomb()
    {
        if (hasFired) return;   // 다중 호출 방지
        hasFired = true;

        Vector3 pos = bombPos != null ? bombPos.position : transform.position;
        if (selfbombName == "Projectile_Zombie_Bomb" && transform.parent &&
            NCZombieShot.TryBurst(enemyController, transform.parent.gameObject, selfbombName, pos)) return;
        enemyController.enemyCombat.SinglePositionAttack(0, selfbombName, enemyController.transform.localScale.x, pos);

        // 여기서 언구독할 필요는 없음 (OnDisable/OnDestroy에서 정리)
        // enemyController.OnDeadEvent -= FireSelfBomb;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (selfBombCollider == null) return;

        if (collision.CompareTag("PlayerBody") || collision.CompareTag("Npc"))
        {
            if (collision.TryGetComponent(out StatsManager statsManager))
            {
                if (statsManager.IgnoreHit)
                    return;
                else
                {
                    enemyController.Dead(playDeathFX, drop);
                }
            }
        }
    }
}
