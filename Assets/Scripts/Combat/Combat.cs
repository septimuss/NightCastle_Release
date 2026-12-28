using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Combat : MonoBehaviour
{
    // 구독한 AttackCollider를 추적해서 OnDisable/OnDestroy 때 언구독
    private readonly List<AttackCollider> subscribedColliders = new();
    [HideInInspector] public Animator anim;
    [HideInInspector] public FXManager effect;

    public Projectile[] projectiles;
    public LaserShooter laser;
    private AttackCollider _lastSource;  // 마지막 히트 발생 콜라이더
    private string projectileName;
    private Transform[] muzzles;

    [HideInInspector] public Collider2D ColliderDetected;
    [HideInInspector] public Vector2 HitPosition;
    [HideInInspector] public bool isBodyCollider = false;
    [HideInInspector] public float activeForceX;
    [HideInInspector] public float activeForceY;
    [HideInInspector] public float activeDamageMultiplier = 1f;

    protected StatsManager statsManager;

    public virtual void Start()
    {
        if(TryGetComponent(out StatsManager _stats))
        {
            statsManager = _stats;
        }
        else
        {
            statsManager = GetComponentInParent<StatsManager>();
        }
        TryGetComponent(out anim);
    }
    void OnEnable()
    {
        CashingColliders();
    }

    void OnDisable()
    {
        UnsubscribeAll();
    }
    private void CashingColliders()
    {
        UnsubscribeAll();
        // 자식의 AttackCollider 수집 (프로젝트 스타일에 맞춰 필요시 캐시 배열 재사용)
        var cols = GetComponentsInChildren<AttackCollider>(includeInactive: true);

        foreach (var col in cols)
        {
            // Combat 참조 등 기존 연결
            col.combat = this;
            // 소유자 정보 주입(없다면)
            if (col.ownerStats == null) col.ownerStats = statsManager;
            col.fromPlayer = statsManager && statsManager.CompareTag("PlayerBody");
            // Body 전용 콜라이더는 Combat 이벤트를 구독하지 않는다
            if (col.isBodyCollider)
            {
                // Body 접촉 데미지는 별도의 BodyContactDamage/Proximity 로직이 처리
                continue;
            }
            col.OnHitWithSource += HitDetectedFrom; // 소스까지 받기

            subscribedColliders.Add(col);
        }
    }
    public void UnsubscribeAll()
    {
        // 안전한 언구독
        for (int i = 0; i < subscribedColliders.Count; i++)
        {
            var col = subscribedColliders[i];
            if (!col) continue;
            col.OnHitWithSource -= HitDetectedFrom;
        }
        subscribedColliders.Clear();
        _lastSource = null; // 안전 초기화
    }
    private void HitDetectedFrom(AttackCollider src)
    {
        _lastSource = src; // 이번 히트의 실제 소스 기록
        HitDetected(); // 기존 로직 재사용
        _lastSource = null;  // 같은 프레임 내 다른 경로와 혼동 방지(원하면 유지해도 됨)
    }

    public virtual void HitDetected()
    {
        if (ColliderDetected == null) return;
        // === 여기서 fromPlayer 판단 ===
        bool attackFromPlayer =
            (_lastSource != null && _lastSource.fromPlayer)
            || (_lastSource && _lastSource.ownerStats && _lastSource.ownerStats.CompareTag("PlayerBody"));

        if (!attackFromPlayer && _lastSource && !_lastSource.isBodyCollider &&
            (_lastSource.bibleSource == BibleSource.Enemy || _lastSource.bibleSource == BibleSource.Auto) &&
            (_lastSource.bibleAttack == BibleAttack.Area || _lastSource.bibleAttack == BibleAttack.Laser) &&
            SanctuaryZone.Guard(ColliderDetected)) return;

        if (attackFromPlayer)
        {
            if (ColliderDetected.TryGetComponent(out BreakableWall breakableWall))
            {
                if (breakableWall.CanBeDestroyed() && !breakableWall.eligosWall)
                {
                    breakableWall.DestroyWall(true);
                    return; // 벽을 파괴했으면 다른 처리는 하지 않음
                }
            }
            if (ColliderDetected.TryGetComponent(out ProjectileController projectile))
            {
                if (projectile.breakable)
                {
                    projectile.ProjectileBreak();
                    projectile.CleanUp();
                }
            }
        }

        if (!ColliderDetected.TryGetComponent(out StatsManager targetStats)) return;
        // 관계별 타격 허용 규칙 처리
        if (statsManager.CompareTag("Enemy") && ColliderDetected.CompareTag("Enemy")) return;
        else if (statsManager.CompareTag("PlayerBody") && !ColliderDetected.CompareTag("Enemy")) return;
        else if (statsManager.CompareTag("Npc") && !ColliderDetected.CompareTag("Enemy")) return;
        else if (statsManager.CompareTag(ColliderDetected.tag)) return;
        float damageMultiplier = _lastSource != null ? Mathf.Max(0f, _lastSource.damageMultiplier) : Mathf.Max(0f, activeDamageMultiplier);
        int scaledAtk = Mathf.RoundToInt(statsManager.stats.atk * damageMultiplier);
        int bodyHitDamage = statsManager.DamageCaculator(statsManager.stats.atk, targetStats.stats.def, false, true);
        int damage = isBodyCollider ? bodyHitDamage : statsManager.DamageCaculator(scaledAtk, targetStats.stats.def, false, false);
        Vector2 direction = (targetStats.transform.position - transform.position).normalized;
        targetStats.TryEnterDamageGate(damage, direction, activeForceX, activeForceY, false);
    }

    public virtual void RangeAttack(int _id, int _damage, float _dir, float _x, float _y)
    {
        RangeAttack(_id, _damage, _dir, _x, _y, null);
    }

    public virtual void RangeAttack(
        int _id,
        int _damage,
        float _dir,
        float _x,
        float _y,
        Action<ProjectileController> onProjectileSpawned)
    {
        if (projectiles == null)
        {
            return;
        }

        foreach (Projectile bullet in projectiles)
        {
            if (bullet.id == _id)
            {
                muzzles = bullet.muzzle;
                projectileName = bullet.prefab.name;
                foreach (Transform pos in muzzles)
                {
                    var projectile = ObjectPoolManager.instance.GetGo(projectileName, pos.position);
                    if (projectile == null)
                    {
                        continue;
                    }

                    ProjectileController rangeWeapon = projectile.GetComponent<ProjectileController>();
                    if (rangeWeapon == null)
                    {
                        continue;
                    }

                    int finalDamage = _damage;
                    if (finalDamage == 0 && statsManager != null)
                    {
                        finalDamage = statsManager.stats.atk;
                    }
                    rangeWeapon.ShootProjectile(finalDamage, _dir, _x, _y);
                    onProjectileSpawned?.Invoke(rangeWeapon);
                }
            }
        }
    }

    public virtual void RangeAttackToTarget(int _id, int _damage, Transform _target, float _speed)
    {
        if (!_target || !BibleRuntime.CanPerceive(GetComponentInParent<EnemyController>(), _target)) return;
        foreach (Projectile bullet in projectiles)
        {
            if (bullet.id == _id)
            {
                muzzles = bullet.muzzle;
                projectileName = bullet.prefab.name;
                foreach (Transform pos in muzzles)
                {
                    var projectile = ObjectPoolManager.instance.GetGo(projectileName, pos.position);
                    ProjectileController rangeWeapon = projectile.GetComponent<ProjectileController>();
                    if (_damage == 0)
                    {
                        _damage = statsManager.stats.atk;
                    }
                    Vector2 direction = (_target.position - projectile.transform.position).normalized;
                    rangeWeapon.ShootProjectileToTarget(_damage, direction, _speed);
                }
            }
        }
    }

    public virtual void RangeAttackRotation(int _id, int _damage, float _dir, float _speed, Quaternion _rotation)
    {
        foreach (Projectile bullet in projectiles)
        {
            if (bullet.id != _id) continue;

            var muzzles = bullet.muzzle;
            var projectileName = bullet.prefab.name;

            foreach (Transform pos in muzzles)
            {
                // 스폰(초기 회전은 전달받은 쿼터니온 사용)
                var projectile = ObjectPoolManager.instance.GetGo(projectileName, pos.position, _rotation);
                ProjectileController rangeWeapon = projectile.GetComponent<ProjectileController>();
                if (_damage == 0)
                {
                    _damage = statsManager.stats.atk;
                }
                // 회전값 -> 2D 진행방향(+X 기준) 변환
                Vector2 direction = (Vector2)(_rotation * Vector3.right);
                if (_dir < 0f)
                {
                    direction = new Vector2(direction.x * _dir, direction.y * _dir);
                }
                rangeWeapon.ShootProjectileToTarget(_damage, direction, _speed);
            }
            break;
        }
    }

    private IEnumerator CoPreFx(
        int _damage,
        string _projectileName,
        string _fxName,
        float _dir,
        Vector2 _pos,
        Action<ProjectileController> onProjectileSpawned = null)
    {
        if (_fxName != "")
        {
            var preFx = ObjectPoolManager.instance.GetGo(_fxName, _pos);
            if (_dir != 0f)
            {
                preFx.transform.localScale = new Vector2(_dir, preFx.transform.localScale.y);
            }
            FXController fx = preFx.GetComponent<FXController>();
            yield return new WaitForSeconds(fx.lifeTime);
        }
        var projectile = ObjectPoolManager.instance.GetGo(_projectileName, _pos);
        if (projectile == null)
        {
            yield break;
        }
        if (_dir != 0f)
        {
            projectile.transform.localScale = new Vector2(_dir, projectile.transform.localScale.y);
        }
        ProjectileController rangeWeapon = projectile.GetComponent<ProjectileController>();
        if (rangeWeapon == null)
        {
            yield break;
        }
        int finalDamage = _damage;
        if (finalDamage == 0 && statsManager != null)
        {
            finalDamage = statsManager.stats.atk;
        }
        rangeWeapon.power = finalDamage;
        onProjectileSpawned?.Invoke(rangeWeapon);
    }

    public virtual void SinglePositionAttack(
        int _damage,
        string _projectileName,
        float _dir,
        Vector2 _pos,
        string _fxName = null,
        Quaternion? _rot = null // ← 선택 인자 (생략 가능)
    )
    {
        SinglePositionAttack(_damage, _projectileName, _dir, _pos, _fxName, _rot, null);
    }

    public virtual void SinglePositionAttack(
        int _damage,
        string _projectileName,
        float _dir,
        Vector2 _pos,
        string _fxName,
        Quaternion? _rot,
        Action<ProjectileController> onProjectileSpawned)
    {
        if (!string.IsNullOrEmpty(_fxName))
        {
            StartCoroutine(CoPreFx(_damage, _projectileName, _fxName, _dir, _pos, onProjectileSpawned));
        }
        else
        {
            // 회전: null이면 프리팹 기본 회전(풀 쪽에서 처리)

            var projectile = ObjectPoolManager.instance.GetGo(_projectileName, _pos, _rot);
            if (projectile == null)
            {
                return;
            }
            var rangeWeapon = projectile.GetComponent<ProjectileController>();
            if (rangeWeapon == null)
            {
                return;
            }
            if (_dir != 0f)
            {
                projectile.transform.localScale = new Vector2(_dir, projectile.transform.localScale.y);
                rangeWeapon.moveDir = new Vector2(projectile.transform.localScale.x, projectile.transform.localScale.y);
            }
            int finalDamage = _damage;
            if (finalDamage == 0 && statsManager != null) finalDamage = statsManager.stats.atk;
            rangeWeapon.power = finalDamage;
            onProjectileSpawned?.Invoke(rangeWeapon);
        }
    }


    public void SelfBomb(int _damage, string _name, Vector2 _pos, EnemyController _self, bool deathFX, bool drop)
    {
        var projectile = ObjectPoolManager.instance.GetGo(_name, _pos);
        ProjectileController rangeWeapon = projectile.GetComponent<ProjectileController>();
        rangeWeapon.IsBlast = true;
        if (_damage == 0)
        {
            _damage = statsManager.stats.atk;
        }
        rangeWeapon.power = _damage;
        _self.Dead(deathFX, drop);
    }

    public virtual void MultyPositionAttack(int _id, int _damage, string _fxName = null)
    {
        foreach (Projectile bullet in projectiles)
        {
            if (bullet.id == _id)
            {
                muzzles = bullet.muzzle;
                projectileName = bullet.prefab.name;
                foreach (Transform pos in muzzles)
                {
                    if (!string.IsNullOrEmpty(_fxName))
                    {
                        StartCoroutine(CoPreFx(_damage, projectileName, _fxName, 0, pos.position));
                    }
                    else
                    {
                        var projectile = ObjectPoolManager.instance.GetGo(projectileName, pos.position);
                        ProjectileController rangeWeapon = projectile.GetComponent<ProjectileController>();
                        if (_damage == 0)
                        {
                            _damage = statsManager.stats.atk;
                        }
                        rangeWeapon.power = _damage;
                    }
                }
            }
        }
    }

    public virtual void HomingAttack(int _id, int _damage, Transform _target, float _dir, float _x, float _y, float _speed)
    {
        if (!_target || !BibleRuntime.CanPerceive(GetComponentInParent<EnemyController>(), _target)) return;
        foreach (Projectile bullet in projectiles)
        {
            if (bullet.id == _id)
            {
                muzzles = bullet.muzzle;
                projectileName = bullet.prefab.name;
                foreach (Transform pos in muzzles)
                {
                    var projectile = ObjectPoolManager.instance.GetGo(projectileName, pos.transform.position);
                    projectile.transform.localScale = new Vector3(_dir, 1f, 1f);
                    ProjectileController rangeWeapon = projectile.GetComponent<ProjectileController>();
                    if (_damage == 0)
                    {
                        _damage = statsManager.stats.atk;
                    }
                    var observer = GetComponentInParent<EnemyController>();
                    rangeWeapon.SeesGrace = observer && observer.SeesGrace;
                    rangeWeapon.FromTrap = observer && observer.isBibleTrap;
                    rangeWeapon.HomingProjectile(_damage, _target, _dir, _x, _y, _speed);
                }
            }
        }
    }

    public virtual void BoomerangAttack(int _id, int _damage, float _dir)
    {
        foreach (Projectile bullet in projectiles)
        {
            if (bullet.id == _id)
            {
                muzzles = bullet.muzzle;
                projectileName = bullet.prefab.name;
                foreach (Transform pos in muzzles)
                {
                    var projectile = ObjectPoolManager.instance.GetGo(projectileName, pos.transform.position);
                    ProjectileController rangeWeapon = projectile.GetComponent<ProjectileController>();
                    if (_damage == 0)
                    {
                        _damage = statsManager.stats.atk;
                    }
                    rangeWeapon.BoomerangProjectile(_damage, _dir);
                }
            }
        }
    }

    public virtual void Laser(bool useTarget, int power, Transform target = null) 
    {
        if (useTarget)
        {
            if (target != null)
            {
                laser.useTargetTransform = true;
                laser.targetTransform = target;
            }
        }
        else
        {
            laser.useTargetTransform = false;
        }
        var shooter = GetComponentInParent<EnemyController>();
        laser.fromTrap = shooter && shooter.isBibleTrap;
        laser.StartLaser(power);
    }

    public virtual void Summon(string _name, Transform _pos)
    {
        EnemyController.SetLineage(ObjectPoolManager.instance.GetGo(_name, _pos.position), GetComponentInParent<EnemyController>());
    }
}
