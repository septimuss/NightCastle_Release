using UnityEngine;
using System.Collections;

public class EnemyDead : PoolAble
{
    [SerializeField] private SpriteRenderer sr;
    [SerializeField] private ParticleSystem particle;

    // 연출 총 길이(초). 값이 커질수록 느리게 진행됨.
    [Header("연출 지속시간(초)")]
    [SerializeField] private float sequenceDuration = 2f;

    // ★ 방출 감쇠(Soft Stop) 시작 시점 = 연출 시간의 비율(0~1)
    // 0 = 시작부터 감쇠, 1 = 연출 끝난 뒤 감쇠
    [Header("Soft Stop 설정 (비율)")]
    [Range(0f, 1f)][SerializeField] private float softStopSeconds = 0.8f; // ← 요구사항대로 '비율'로 재해석
    // 감쇠에 소요될 시간 = sequenceDuration * softStopDurationRatio
    [Range(0f, 1f)][SerializeField] private float softStopDurationRatio = 0.2f;

    [Header("Particle Move")]
    [SerializeField] private float particleTarget;

    [Header("SFX")]
    [SerializeField] private string SFXName = "enemyDead";

    static readonly int ID_HitBlend = Shader.PropertyToID("_HitEffectBlend");
    static readonly int ID_FadeAmt = Shader.PropertyToID("_FadeAmount");

    private MaterialPropertyBlock mpb;
    private Vector3 particleStartLocalPos;
    private bool isRunning;

    private void Awake()
    {
        if (!sr) TryGetComponent(out sr);
        if (!particle && transform.childCount > 0)
            transform.GetChild(0).TryGetComponent(out particle);

        mpb = new MaterialPropertyBlock();
        if (particle) particleStartLocalPos = particle.transform.localPosition;
    }

    private void OnEnable()
    {
        Init();
        if (!isRunning) StartCoroutine(RunSequence());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (particle)
        {
            particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particle.transform.localPosition = particleStartLocalPos;
        }
        if (sr)
        {
            sr.GetPropertyBlock(mpb);
            mpb.SetFloat(ID_FadeAmt, 0f);
            sr.SetPropertyBlock(mpb);
        }
        isRunning = false;
    }

    private void Init()
    {
        // 셰이더 초기화
        sr.GetPropertyBlock(mpb);
        mpb.SetFloat(ID_HitBlend, 1f);
        mpb.SetFloat(ID_FadeAmt, 0f);
        sr.SetPropertyBlock(mpb);

        // 파티클 기본값
        var main = particle.main;
        main.startLifetime = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
#if UNITY_2020_2_OR_NEWER
        main.useUnscaledTime = false; // ← timeScale 영향 받게 고정
#endif

        var col = particle.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(
            new Gradient
            {
                colorKeys = new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                alphaKeys = new[]
                {
                    new GradientAlphaKey(1f, 0.5f),
                    new GradientAlphaKey(0f, 1f)
                }
            });

        var size = particle.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0.0f, 1.0f),
                new Keyframe(0.5f, 1.0f),
                new Keyframe(1.0f, 0.0f)
            ));

        particle.transform.localPosition = particleStartLocalPos;
    }

    private IEnumerator SoftStopEmission(float duration)
    {
        var emission = particle.emission;
        float startRate = emission.rateOverTime.constant;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime; // timeScale 영향
            float k = duration > 0f ? Mathf.Clamp01(t / duration) : 1f;
            emission.rateOverTime = Mathf.Lerp(startRate, 0f, k);
            yield return null;
        }
        particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private IEnumerator RunSequence()
    {
        isRunning = true;

        float startY = particle.transform.localPosition.y;
        float targetY = particleTarget;

        particle.Play();
        SoundManager.Instance.PlaySound2D(SFXName, 0f, false, SoundType.SFX);

        float duration = Mathf.Max(0.0001f, sequenceDuration);
        float t = 0f;                // 0~1 진행도
        float elapsed = 0f;          // 경과 시간(초)
        bool softStopStarted = false;

        // 비율 → 실제 시작 시각과 감쇠 시간(초)로 변환
        float softStopStartTime = Mathf.Max(0f, softStopSeconds) * duration;                 // 언제부터 감쇠 시작할지
        float softStopDuration = Mathf.Clamp01(softStopDurationRatio) * duration;           // 감쇠에 걸리는 시간

        // 메인 연출(페이드/이동) 루프
        while (t < 1f)
        {
            float dt = Time.deltaTime;      // timeScale 영향
            elapsed += dt;
            t = Mathf.Min(1f, elapsed / duration);

            // 페이드(동기화)
            sr.GetPropertyBlock(mpb);
            mpb.SetFloat(ID_FadeAmt, t);
            sr.SetPropertyBlock(mpb);

            // 파티클 이동(동기화)
            var lp = particle.transform.localPosition;
            lp.y = Mathf.LerpUnclamped(startY, targetY, t);
            particle.transform.localPosition = lp;

            // 감쇠 시작 타이밍: 비율에 도달하면 즉시 시작(아직 시작 안했을 때)
            if (!softStopStarted && elapsed >= softStopStartTime && softStopStartTime < duration)
            {
                softStopStarted = true;
                StartCoroutine(SoftStopEmission(softStopDuration));
            }

            yield return null;
        }

        // 종료 스냅
        sr.GetPropertyBlock(mpb);
        mpb.SetFloat(ID_FadeAmt, 1f);
        sr.SetPropertyBlock(mpb);

        var final = particle.transform.localPosition;
        final.y = targetY;
        particle.transform.localPosition = final;

        // 만약 시작 비율이 1(= 연출 끝난 뒤 적용)이라면 여기서 감쇠 시작
        if (!softStopStarted)
        {
            softStopStarted = true;
            yield return StartCoroutine(SoftStopEmission(softStopDuration));
        }
        else
        {
            // 이미 감쇠를 시작했다면, 파티클이 사라질 때까지 대기
            yield return new WaitUntil(() => !particle.IsAlive(true));
        }

        ReleaseObject();
        isRunning = false;
    }
}
