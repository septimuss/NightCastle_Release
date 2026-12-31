using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.ParticleSystemJobs;
using UnityEngine.Tilemaps;

public class FXManager : MonoBehaviour
{
    private readonly HashSet<GameObject> _spawnedFX = new HashSet<GameObject>();
    private SpriteRenderer spriteRenderer;
    private TilemapRenderer tilemapRenderer;
    private Material material;
    private MaterialPropertyBlock mpb;
    [SerializeField] public ParticleSystem dashFXParticle;
    [SerializeField] public ParticleSystem dustFX;
    [SerializeField] public ParticleSystem buffFX;
    [SerializeField] public Transform fxNode;
    [SerializeField] private TrailRenderer trail;

    private float flashDuration = 0.5f; // hit 시 하얗게 변하는 처리의 시간. FX 표시시간이 아니다.

    private void Awake()
    {
        Init();
    }

    public void Untrack(GameObject fx)
    {
        _spawnedFX.Remove(fx);
    }
    public void Init()
    {
        if (afterimage) afterimage.ClearNow();
        if (spriteRenderer == null)
        {
            if (TryGetComponent(out SpriteRenderer _sprite))
            {
                spriteRenderer = _sprite;
                mpb = new MaterialPropertyBlock();
            }
        }
        if (spriteRenderer == null)
        {
            return;
        }
        spriteRenderer.GetPropertyBlock(mpb);
        mpb.SetFloat("_HitEffectGlow", 0f);
        mpb.SetFloat("_HitEffectBlend", 0f);
        spriteRenderer.SetPropertyBlock(mpb);
    }
    public void FlashMaterial(float glow, float blend, float duration, bool fadein)
    {
        spriteRenderer.GetPropertyBlock(mpb);
        mpb.SetFloat("_HitEffectGlow", glow);
        mpb.SetFloat("_HitEffectBlend", blend);
        spriteRenderer.SetPropertyBlock(mpb);
        if (fadein)
        {
            StartCoroutine(DamageFlasher(duration));
        }
        else
        {
            StartCoroutine(WhiteOut(duration));
        }
    }
    public void PlayHitFX(string fxName)
    {
        FlashMaterial(3f, 1f, flashDuration, true);
        PlayFX(fxName, fxNode, attach: false, inheritFacingX: true);
        SoundManager.Instance.PlaySound2D("hit", 0f, false, SoundType.SFX);
    }
    private IEnumerator DamageFlasher(float duration)
    {
        //Lerp the flash amount
        float currentFlashAmount = 0f;
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            currentFlashAmount = Mathf.Lerp(1f, 0f, (elapsedTime / duration));
            SetHitFXAmount(currentFlashAmount);
            yield return null;
        }
    }
    private IEnumerator WhiteOut(float duration)
    {
        //Lerp the flash amount
        float currentFlashAmount = 0f;
        float elapsedTime = 0f;
        while (elapsedTime < 1f)
        {
            elapsedTime += Time.deltaTime / duration;
            currentFlashAmount = Mathf.Lerp(0f, 1f, (elapsedTime));
            SetHitFXAmount(currentFlashAmount);
            yield return null;
        }
    }
    private void SetHitFXAmount(float _amount)
    {
        spriteRenderer.GetPropertyBlock(mpb);
        mpb.SetFloat("_HitEffectGlow", _amount);
        mpb.SetFloat("_HitEffectBlend", _amount);
        spriteRenderer.SetPropertyBlock(mpb);
    }
    public void PlayHitFXTileMap()
    {
        tilemapRenderer = GetComponent<TilemapRenderer>();
    }
    /// <summary>
    /// 먼지/바닥 입자 등, 이름으로 프리팹을 꺼내 재생.
    /// - prefabName: 풀에서 꺼낼 프리팹 이름
    /// - node: 기준 트랜스폼(없으면 fxNode → this 순)
    /// - attach: true면 node에 부착
    /// - localOffset: attach 시 로컬 오프셋
    /// - inheritFacingX: 부모 scale.x 부호 상속(2D 좌우 반전 대응)
    /// - matchRotation: 부모 회전과 일치시킬지
    /// - facingRef: localScale.x를 참조할 transform
    /// 반환: 생성된 FX GameObject
    /// </summary>
    public virtual GameObject PlayFX(
    string prefabName,
    Vector3 worldPos,
    bool attach = false,
    Transform parent = null,
    Vector3? localOffset = null,
    bool inheritFacingX = true,
    bool matchRotation = false,
    Transform facingRef = null)
    {
        if (string.IsNullOrEmpty(prefabName))
        {
            Debug.LogWarning("[FXManager] prefabName is null or empty.");
            return null;
        }
        var fx = ObjectPoolManager.instance.GetGo(prefabName, worldPos);
        if (fx == null)
        {
            Debug.LogWarning($"[FXManager] Failed to get FX: {prefabName}");
            return null;
        }
        _spawnedFX.Add(fx);
        // 추가: 자동 언트래킹 트래커 부착
        if (!fx.TryGetComponent<FXTracker>(out var tracker))
        {
            tracker = fx.AddComponent<FXTracker>();
        }
        tracker.owner = this;
        if (attach)
        {
            Transform targetParent = parent != null ? parent : (fxNode != null ? fxNode : this.transform);

            // 부모 변경 시 월드 좌표 유지 → 이후 로컬값을 ‘명시적’으로 세팅
            fx.transform.SetParent(targetParent, worldPositionStays: true);

            // 부모 회전 매칭 or 로컬 초기화
            if (matchRotation)
                fx.transform.rotation = targetParent.rotation;
            else
                fx.transform.localRotation = Quaternion.identity;

            // 로컬 좌표는 ‘더하기(+=)’가 아니라 ‘대입(=)’으로 기준점 고정
            fx.transform.localPosition = localOffset.HasValue ? localOffset.Value : Vector3.zero;

            // 스케일도 이전 부모의 잔여 영향을 제거
            fx.transform.localScale = Vector3.one;
        }
        // 좌우 반전 상속 전에 스케일을 리셋한 덕에 왜곡 없이 반전 적용
        if (facingRef != null)
        {
            ApplyFacing(fx, facingRef);
        }
        else if (inheritFacingX)
        {
            Transform basis = parent;
            if (basis == null)
                basis = attach ? (fx.transform.parent != null ? fx.transform.parent : this.transform)
                               : (fxNode != null ? fxNode : this.transform);
            ApplyFacing(fx, basis);
        }
        fx.TryGetComponent(out ParticleSystem particle);
        if (particle != null)
        {
            // 최초/재사용 모두 동일하게 ‘지금’ 시작
            particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particle.Clear(true);
            particle.Play(true);
        }
        return fx;
    }

    /// <summary>
    /// 노드(Transform) 기준으로 재생하는 오버로드.
    /// node가 null이면 this.transform 기준으로 동작.
    /// </summary>
    public GameObject PlayFX(
        string prefabName,
        Transform node,
        bool attach = false,
        Vector3? localOffset = null,
        bool inheritFacingX = true,
        bool matchRotation = false)
    {
        Transform t = node != null ? node : this.transform;
        return PlayFX(prefabName, t.position, attach, t, localOffset, inheritFacingX, matchRotation);
    }
    // X축 좌우만 참조 Transform 기준으로 맞춤
    private void ApplyFacing(GameObject fx, Transform src)
    {
        if (!fx || src == null) return;
        float sign = Mathf.Sign(src.lossyScale.x == 0f ? 1f : src.lossyScale.x);
        var s = fx.transform.localScale;
        s.x = Mathf.Abs(s.x) * (sign >= 0f ? 1f : -1f);
        fx.transform.localScale = s;
    }

    /// <summary>
    /// 먼지/바닥 입자 등, 이름으로 프리팹을 꺼내 재생.
    /// - dustName: 풀에서 꺼낼 프리팹 이름
    /// - node: 기준 트랜스폼(없으면 fxNode → this 순)
    /// - attach: true면 node에 부착
    /// - localOffset: attach 시 로컬 오프셋
    /// - inheritFacingX: 부모 scale.x 부호 상속(2D 좌우 반전 대응)
    /// - matchRotation: 부모 회전과 일치시킬지
    /// 반환: 생성된 FX GameObject
    /// </summary>
    public virtual GameObject CreateParticle(
        string name,
        Transform node = null,
        bool attach = false,
        Vector3? localOffset = null,
        bool inheritFacingX = true,
        bool matchRotation = false,
        Transform facingRef = null)
    {
        Transform t = node != null ? node : (fxNode != null ? fxNode : this.transform);
        // 기존 PlayFX 오버로드를 그대로 활용
        var fx = PlayFX(name, t, attach, localOffset, inheritFacingX, matchRotation);
        // PlayFX 내부에서 이미 _spawnedFX.Add(fx) 수행
        return fx;
    }


    public void TrailStart()
    {
        if (trail != null)
        {
            trail.enabled = true;
        }
    }

    private NightCastle.Afterimages.NCAfterimageEmitter afterimage;
    public void DashFX(bool _active, float _dir)
    {
        if (!_active)
        {
            if (afterimage) afterimage.StopTrail();
        }
        else if (NightCastle.Afterimages.NCAfterimageEmitter.StartTrail(this, ref afterimage))
        {
            // This particle is dedicated to the legacy silhouette. Dust and smoke are independent.
            if (dashFXParticle && dashFXParticle.gameObject != gameObject &&
                !transform.IsChildOf(dashFXParticle.transform) && dashFXParticle.gameObject.activeSelf)
                dashFXParticle.gameObject.SetActive(false);
            return;
        }

        if (!dashFXParticle || dashFXParticle.gameObject == gameObject ||
            transform.IsChildOf(dashFXParticle.transform)) return;
        if (_dir != 0f)
        {
            var scale = dashFXParticle.transform.localScale;
            scale.x = _dir;
            dashFXParticle.transform.localScale = scale;
        }
        dashFXParticle.gameObject.SetActive(_active);
    }
    public void CreateDust()
    {
        if (dustFX != null)
        {
            dustFX.Play();
        }
    }
    /// <summary>
    /// 개별 FX를 수동 해제(풀로 반환 또는 비활성화).
    /// forceStop=true면 파티클/트레일/오디오를 즉시 정지·비움.
    /// </summary>
    public void ReleaseFX(GameObject fx, bool forceStop = false)
    {
        if (!fx) return; // Destroy된 경우 방어

        if (forceStop && fx.activeInHierarchy)
        {
            // 현재 재생중인 비주얼을 즉시 정지
            ForceStopVisuals(fx);
        }

        if (fx.TryGetComponent<PoolAble>(out var pool))
        {
            pool.ReleaseObject();      // 풀로 즉시 복귀(비활성 처리 포함)
        }
        else
        {
            fx.SetActive(false);       // 풀 미연동 프리팹도 화면에서 즉시 사라짐
        }
        if (trail != null)
        {
            trail.Clear();
            trail.enabled = false;
        }
        _spawnedFX.Remove(fx);
    }


    /// <summary>
    /// 이 매니저가 생성한 FX 전부 정리.
    /// (자동 수명으로 비활성화된 항목도 포함, 종료 후 트래킹 클리어)
    /// </summary>
    public virtual void Clear()
    {
        if (afterimage) afterimage.ClearNow();
        if (_spawnedFX.Count == 0) return;

        var buffer = new List<GameObject>(_spawnedFX);
        foreach (var fx in buffer)
        {
            if (!fx)            // 이미 Destroy된 경우
            {
                _spawnedFX.Remove(fx);
                continue;
            }

            // 현재 재생중이든 아니든, 전부 강제 정지 후 즉시 해제
            ReleaseFX(fx, forceStop: true);
        }

        _spawnedFX.Clear();
    }
    private void ForceStopVisuals(GameObject fx)
    {
        if (!fx) return;

        // 파티클 전부 정지 + 클리어
        var pss = fx.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < pss.Length; i++)
        {
            var ps = pss[i];
            if (!ps) continue;
            // 즉시 멈추고 잔여 파티클 제거
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Clear(true);
        }

        // 트레일 비우기
        var trails = fx.GetComponentsInChildren<TrailRenderer>(true);
        for (int i = 0; i < trails.Length; i++)
        {
            trails[i]?.Clear();
        }

        // 오디오 중지
        var audios = fx.GetComponentsInChildren<AudioSource>(true);
        for (int i = 0; i < audios.Length; i++)
        {
            audios[i]?.Stop();
        }
    }

    //중첩 클래스
    public class FXTracker : MonoBehaviour
    {
        [HideInInspector] public FXManager owner;

        private void OnDisable()
        {
            // 수명 종료(풀 복귀)로 비활성화될 때 자동 언트래킹
            owner?.Untrack(gameObject);
        }

        private void OnDestroy()
        {
            // 완전 파괴 시에도 안전하게 언트래킹
            owner?.Untrack(gameObject);
        }
    }
}
