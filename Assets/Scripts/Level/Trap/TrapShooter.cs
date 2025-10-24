using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrapShooter : MonoBehaviour
{
    [Header("발사체 설정")]
    [SerializeField] private string projectileName;
    [SerializeField] private Transform[] muzzles;
    [SerializeField] private bool randomMuzzle = false;

    [Header("데미지 설정 (MHP 비율)")]
    [SerializeField] private float damageRatio = 0.1f; // MHP의 10%

    [Header("발사 설정")]
    [SerializeField] private float fireRate = 1f; // 초당 발사 횟수
    [SerializeField] private float projectileSpeedX = 5f;
    [SerializeField] private float projectileSpeedY = 0f;
    [SerializeField] private bool aimAtTarget = true; // 타겟을 향해 발사할지 여부

    [Header("시야 설정")]
    [SerializeField] private float detectionRange = 10f; // 감지 범위
    [SerializeField] private bool ignoreWalls = false; // 벽을 무시하고 발사할지 여부

    private Transform target;
    private bool canShoot = false;
    private Coroutine shootCoroutine;
    private LayerMask sightLayerMask;
    private CircleCollider2D detectionCollider; // 감지용 트리거 콜라이더

    private void Start()
    {
        if (ignoreWalls)
        {
            sightLayerMask = LayerMask.GetMask("PlayerBody");
        }
        else
        {
            sightLayerMask = LayerMask.GetMask("Ground", "PlayerBody");
        }

        if (muzzles.Length == 0)
        {
            Debug.LogError($"{gameObject.name}: muzzle이 설정되지 않았습니다!");
        }

        // 감지용 트리거 콜라이더 생성
        SetupDetectionCollider();
    }

    private void OnValidate()
    {
        // 인스펙터에서 값 변경 시 콜라이더 크기 업데이트
        if (detectionCollider != null)
        {
            detectionCollider.radius = detectionRange;
        }
    }

    private void SetupDetectionCollider()
    {
        // 기존에 CircleCollider2D가 있는지 확인
        detectionCollider = GetComponent<CircleCollider2D>();

        if (detectionCollider == null)
        {
            detectionCollider = gameObject.AddComponent<CircleCollider2D>();
        }

        detectionCollider.isTrigger = true;
        detectionCollider.radius = detectionRange;
    }

    private void Update()
    {
        // 타겟이 있을 때만 시야 체크
        if (target != null)
        {
            CheckSight();
        }

        if (canShoot && shootCoroutine == null)
        {
            shootCoroutine = StartCoroutine(ShootRoutine());
        }
        else if (!canShoot && shootCoroutine != null)
        {
            StopCoroutine(shootCoroutine);
            shootCoroutine = null;
        }
    }

    private void CheckSight()
    {
        if (target == null)
        {
            canShoot = false;
            return;
        }

        // 시야 체크 (레이캐스트)
        if (!ignoreWalls)
        {
            Vector2 direction = (target.position - transform.position).normalized;
            float distance = Vector2.Distance(transform.position, target.position);
            RaycastHit2D hit = Physics2D.Raycast(transform.position, direction, distance, sightLayerMask);

            if (hit.collider != null && hit.collider.CompareTag("PlayerBody"))
            {
                canShoot = true;
            }
            else
            {
                canShoot = false;
            }
        }
        else
        {
            canShoot = true; // 벽 무시하면 트리거 범위 내에 있으면 발사
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("PlayerBody"))
        {
            target = other.transform;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("PlayerBody") && other.transform == target)
        {
            target = null;
            canShoot = false;
        }
    }

    private IEnumerator ShootRoutine()
    {
        while (canShoot)
        {
            Shoot();
            yield return new WaitForSeconds(1f / fireRate);
        }
    }

    private void Shoot()
    {
        if (muzzles.Length == 0) return;

        Transform selectedMuzzle;

        // 랜덤 muzzle 선택 또는 첫 번째 muzzle 사용
        if (randomMuzzle && muzzles.Length > 1)
        {
            selectedMuzzle = muzzles[Random.Range(0, muzzles.Length)];
        }
        else
        {
            selectedMuzzle = muzzles[0];
        }

        // 오브젝트풀에서 발사체 가져오기
        var projectile = ObjectPoolManager.instance.GetGo(projectileName, selectedMuzzle.position);
        if (projectile.TryGetComponent(out ProjectileController controller))
        {
            // MHP 비율 데미지 계산
            int damage = 0;
            if (target != null && target.TryGetComponent(out StatsManager targetStats))
            {
                damage = Mathf.RoundToInt(targetStats.stats.maxHp * damageRatio);
            }

            // 발사 방향 계산
            float dirX = projectileSpeedX;
            float dirY = projectileSpeedY;
            float direction = 1f;

            if (aimAtTarget && target != null)
            {
                Vector2 shootDirection = (target.position - selectedMuzzle.position).normalized;
                direction = Mathf.Sign(shootDirection.x);
                dirX = shootDirection.x * Mathf.Abs(projectileSpeedX);
                dirY = shootDirection.y * Mathf.Abs(projectileSpeedX);
            }
            else
            {
                direction = Mathf.Sign(transform.localScale.x);
                dirX *= direction;
            }

            // 함정용 플래그 설정
            controller.isTrapProjectile = true;
            controller.trapDamageRatio = damageRatio;

            // 발사
            controller.ShootProjectile(damage, direction, dirX, dirY);
        }
    }

    // 발사 중지 (외부에서 호출 가능)
    public void StopShooting()
    {
        canShoot = false;
        if (shootCoroutine != null)
        {
            StopCoroutine(shootCoroutine);
            shootCoroutine = null;
        }
    }

    // 발사 시작 (외부에서 호출 가능)
    public void StartShooting()
    {
        canShoot = true;
    }

    // 감지 범위 설정 (런타임에서 조정 가능)
    public void SetDetectionRange(float range)
    {
        detectionRange = range;
        if (detectionCollider != null)
        {
            detectionCollider.radius = range;
        }
    }

    private void OnDrawGizmosSelected()
    {
        // 감지 범위 표시
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        // muzzle 위치 표시
        if (muzzles != null)
        {
            Gizmos.color = Color.blue;
            foreach (var muzzle in muzzles)
            {
                if (muzzle != null)
                {
                    Gizmos.DrawWireSphere(muzzle.position, 0.2f);
                }
            }
        }
    }
}