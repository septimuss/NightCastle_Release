using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OrbitProjectile : MonoBehaviour
{
    [Header("Orbit Settings")]
    [SerializeField] private Transform target;
    [SerializeField] private string projectilePrefabName;
    [SerializeField][Range(1, 8)] private int projectileCount = 4;
    [SerializeField] private float radius = 2f;
    [SerializeField] private float rotateSpeed = 90f; // degree per second
    [SerializeField] private bool clockwise = true; // 회전 방향 고정

    private List<GameObject> orbitProjectiles = new List<GameObject>();
    private float currentAngle = 0f;
    private bool isActive = false;

    // 캐싱용 변수들
    private Vector3 reusableOffset = Vector3.zero;
    private float[] preCalculatedAngles;
    private int nullCheckCounter = 0;
    private const int NULL_CHECK_INTERVAL = 10; // 10프레임마다 체크

    private void Start()
    {
        // 각도 미리 계산
        PreCalculateAngles();
    }
    private void PreCalculateAngles()
    {
        preCalculatedAngles = new float[projectileCount];
        float angleStep = 360f / projectileCount;
        for (int i = 0; i < projectileCount; i++)
        {
            preCalculatedAngles[i] = angleStep * i;
        }
    }

    public void ActiveBarrier(int power)
    {
        TryActiveBarrier(power, null);
    }

    public virtual bool TryActiveBarrier(int power, Action<ProjectileController> onProjectileSpawned = null)
    {
        // 타겟 또는 풀이 없으면 기존 상태를 유지한 채 실패 반환
        if (target == null || ObjectPoolManager.instance == null || !ObjectPoolManager.instance.HasPool(projectilePrefabName))
        {
            return false;
        }

        if (preCalculatedAngles == null || preCalculatedAngles.Length != projectileCount)
        {
            PreCalculateAngles();
        }

        // 기존 projectile들 제거
        ClearProjectiles();

        // 새로운 projectile들 생성
        CreateOrbitProjectiles(power, onProjectileSpawned);
        isActive = orbitProjectiles.Count > 0;
        return isActive;
    }

    public void DisableBarrier()
    {
        // projectile들은 자체 lifeTime이나 hit으로 release되므로 
        // 여기서는 단순히 비활성화만 처리
        isActive = false;
        orbitProjectiles.Clear();
    }

    private void FixedUpdate()
    {
        if (!isActive || target == null || orbitProjectiles.Count == 0) return;

        // null 체크를 간헐적으로만 수행
        nullCheckCounter++;
        if (nullCheckCounter >= NULL_CHECK_INTERVAL)
        {
            nullCheckCounter = 0;
            if (RemoveNullProjectiles() && orbitProjectiles.Count == 0)
            {
                isActive = false;
                return;
            }
        }

        UpdateRotation();
    }


    private void CreateOrbitProjectiles(int power, Action<ProjectileController> onProjectileSpawned)
    {
        for (int i = 0; i < projectileCount; i++)
        {
            GameObject projectile = ObjectPoolManager.instance.GetGo(projectilePrefabName, target.position);
            if (projectile != null)
            {
                // ProjectileController 설정
                if (projectile.TryGetComponent<ProjectileController>(out var controller))
                {
                    controller.power = power;
                    onProjectileSpawned?.Invoke(controller);
                }

                orbitProjectiles.Add(projectile);
            }
        }

        // 초기 각도 설정
        currentAngle = 0f;

        // 초기 위치 설정
        //UpdateRotation();
    }

    private void UpdateRotation()
    {
        // 회전 각도 업데이트
        float speedMultiplier = clockwise ? 1f : -1f;
        currentAngle += rotateSpeed * speedMultiplier * Time.fixedDeltaTime;
        if (currentAngle >= 360f) currentAngle -= 360f;
        if (currentAngle < 0f) currentAngle += 360f;

        Vector3 targetPos = target.position; // 한번만 참조

        for (int i = 0; i < orbitProjectiles.Count; i++)
        {
            GameObject projectile = orbitProjectiles[i];
            if (projectile == null) continue;

            // 미리 계산된 각도 사용
            float totalAngle = (currentAngle + preCalculatedAngles[i]) * Mathf.Deg2Rad;

            // 기존 Vector3 재사용
            reusableOffset.x = Mathf.Cos(totalAngle) * radius;
            reusableOffset.y = Mathf.Sin(totalAngle) * radius;

            // Transform 직접 수정 (new Vector3 생성 방지)
            Transform projectileTransform = projectile.transform;
            projectileTransform.position = targetPos + reusableOffset;
            projectileTransform.rotation = Quaternion.AngleAxis(totalAngle * Mathf.Rad2Deg + 90f, Vector3.forward);
        }
    }

    private bool RemoveNullProjectiles()
    {
        bool hasRemoved = false;
        for (int i = orbitProjectiles.Count - 1; i >= 0; i--)
        {
            if (orbitProjectiles[i] == null || !orbitProjectiles[i].activeInHierarchy)
            {
                orbitProjectiles.RemoveAt(i);
                hasRemoved = true;
            }
        }
        return hasRemoved;
    }

    private void ClearProjectiles()
    {
        for (int i = orbitProjectiles.Count - 1; i >= 0; i--)
        {
            if (orbitProjectiles[i] != null && orbitProjectiles[i].activeInHierarchy)
            {
                if (orbitProjectiles[i].TryGetComponent<ProjectileController>(out var controller))
                {
                    controller.CleanUp();
                    // ProjectileController의 CleanUp에서 ReleaseObject 호출됨
                }
            }
        }
        orbitProjectiles.Clear();
    }

    private void OnDestroy()
    {
        // Destroy 시에만 강제 정리
        if (orbitProjectiles.Count > 0)
        {
            ClearProjectiles();
        }
    }

    // 디버그용 기즈모
    private void OnDrawGizmosSelected()
    {
        if (target != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(target.position, radius);

            // projectile 위치 표시
            if (Application.isPlaying && isActive)
            {
                float angleStep = 360f / projectileCount;
                for (int i = 0; i < projectileCount; i++)
                {
                    float angle = angleStep * i * Mathf.Deg2Rad;
                    float directionMultiplier = Mathf.Sign(target.localScale.x);
                    Vector3 pos = target.position + new Vector3(
                        Mathf.Cos(angle) * radius * directionMultiplier,
                        Mathf.Sin(angle) * radius,
                        0f
                    );
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawWireSphere(pos, 0.2f);
                }
            }
        }
    }
}