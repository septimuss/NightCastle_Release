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

    private readonly List<ProjectileController> orbitProjectiles = new List<ProjectileController>(8);
    private float castSpeedScale = 1f;
    private float currentAngle = 0f;
    private bool isActive = false;

    // 캐싱용 변수들
    private Vector3 reusableOffset = Vector3.zero;
    private float[] preCalculatedAngles;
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
        if (isActive && onProjectileSpawned != null) UpdateRotation(0f);
        return isActive;
    }

    public void DisableBarrier()
    {
        // projectile들은 자체 lifeTime이나 hit으로 release되므로 
        // 여기서는 단순히 비활성화만 처리
        isActive = false;
        foreach (var projectile in orbitProjectiles)
            if (projectile && projectile.OrbitOwner == this) projectile.OrbitOwner = null;
        orbitProjectiles.Clear();
        castSpeedScale = 1f;
    }

    private void FixedUpdate()
    {
        if (!isActive || target == null || orbitProjectiles.Count == 0) return;

        UpdateRotation(Time.fixedDeltaTime);
    }

    private void CreateOrbitProjectiles(int power, Action<ProjectileController> onProjectileSpawned)
    {
        castSpeedScale = 1f;
        currentAngle = 0f;
        for (int i = 0; i < projectileCount; i++)
        {
            GameObject projectile = ObjectPoolManager.instance.GetGo(projectilePrefabName, target.position);
            if (!projectile || !projectile.TryGetComponent(out ProjectileController controller)) continue;
            controller.power = power;
            onProjectileSpawned?.Invoke(controller);
            controller.OrbitOwner = this;
            if (controller.BibleState.TryGetValue(BibleAbilityEffectKey.OrbitSpeedScale, out float scale))
                castSpeedScale = scale;
            orbitProjectiles.Add(controller);
        }
    }

    private void UpdateRotation(float deltaTime)
    {
        float speedMultiplier = clockwise ? 1f : -1f;
        currentAngle += rotateSpeed * castSpeedScale * speedMultiplier * deltaTime;
        if (currentAngle >= 360f) currentAngle -= 360f;
        if (currentAngle < 0f) currentAngle += 360f;

        Vector3 targetPos = target.position; // 한번만 참조

        bool any = false;
        for (int i = 0; i < orbitProjectiles.Count; i++)
        {
            ProjectileController projectile = orbitProjectiles[i];
            // Leave gaps so a consumed shield never moves its neighbours to a new slot.
            if (!projectile || projectile.OrbitOwner != this || !projectile.gameObject.activeInHierarchy)
            {
                orbitProjectiles[i] = null;
                continue;
            }
            any = true;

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
        if (!any) DisableBarrier();
    }

    private void ClearProjectiles()
    {
        foreach (var projectile in orbitProjectiles)
        {
            if (projectile && projectile.OrbitOwner == this && projectile.gameObject.activeInHierarchy)
                projectile.CleanUp();
        }
        orbitProjectiles.Clear();
        castSpeedScale = 1f;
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