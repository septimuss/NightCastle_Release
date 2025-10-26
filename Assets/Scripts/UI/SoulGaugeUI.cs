using UnityEngine;
using UnityEngine.UI;
using System;

public class SoulGaugeUI : MonoBehaviour
{
    [Header("Images")]
    [SerializeField] private Image fillImage;   // main gauge fill (0~1)
    [SerializeField] private Image slowImage;   // delayed gauge fill (optional)

    [Header("Animation")]
    [SerializeField] private float lerpSpeed = 5f;   // fill 보간 속도
    [SerializeField] private float slowLerp = 0.5f;  // slowImage 보간 속도

    [Header("MAX FX (uses UIPulseWhenActive)")]
    [Tooltip("MAX 시 켜질 FX 오브젝트 (내부에 UIPulseWhenActive가 붙어 있다고 가정). 초기에는 비활성화 권장")]
    [SerializeField] private GameObject maxFxObject;
    [Range(0.9f, 1f)][SerializeField] private float maxThreshold = 0.999f;
    [Range(0f, 0.1f)][SerializeField] private float hysteresis = 0.02f;
    [SerializeField] private bool playOncePerMax = true;

    public event Action OnMaxReached;
    public event Action OnMaxLost;

    private float targetNorm;     // 외부에서 세팅되는 0~1 값
    private float currentNorm;    // 내부 보간 값
    private bool hasAnnouncedMax; // MAX 재생 1회 제한

    private void Awake()
    {
        if (maxFxObject) maxFxObject.SetActive(false);
        if (fillImage) currentNorm = fillImage.fillAmount;
        if (slowImage) slowImage.fillAmount = currentNorm;
    }

    private void Update()
    {
        // 메인 게이지 보간
        if (fillImage)
        {
            currentNorm = Mathf.Lerp(currentNorm, targetNorm, lerpSpeed * Time.deltaTime);
            fillImage.fillAmount = currentNorm;
        }

        // 딜레이 게이지 보간
        if (slowImage)
        {
            if (!Mathf.Approximately(slowImage.fillAmount, currentNorm))
                slowImage.fillAmount = Mathf.Lerp(slowImage.fillAmount, currentNorm, slowLerp * Time.deltaTime);
        }

        CheckMaxState();
    }

    private void CheckMaxState()
    {
        // 올라가서 MAX 도달
        if (!hasAnnouncedMax && currentNorm >= maxThreshold)
        {
            hasAnnouncedMax = playOncePerMax ? true : false;
            SetMaxFx(true);
            OnMaxReached?.Invoke();
        }
        // 내려와서 MAX 해제(히스테리시스)
        else if (currentNorm < Mathf.Clamp01(maxThreshold - hysteresis))
        {
            if (hasAnnouncedMax) OnMaxLost?.Invoke();
            hasAnnouncedMax = false;
            SetMaxFx(false);
        }
    }

    private void SetMaxFx(bool on)
    {
        if (!maxFxObject) return;
        // Animator 없이 UIPulseWhenActive만 사용 → 단순 On/Off
        maxFxObject.SetActive(on);
    }

    /// <summary> SOUL 현재값/최대값으로 게이지 세팅 (0~1 정규화 내부 처리) </summary>
    public void SetSoul(float current, float max)
    {
        float norm = 0f;
        if (max > 0f) norm = Mathf.Clamp01(current / max);
        SetNormalized(norm);
    }

    /// <summary> 0~1 정규화 값으로 직접 세팅 </summary>
    public void SetNormalized(float normalized)
    {
        targetNorm = Mathf.Clamp01(normalized);
    }

    /// <summary> 즉시 반영(로드/씬 전환 직후 등) </summary>
    public void SetSoulImmediate(float current, float max)
    {
        float norm = 0f;
        if (max > 0f) norm = Mathf.Clamp01(current / max);
        SetNormalizedImmediate(norm);
    }

    public void SetNormalizedImmediate(float normalized)
    {
        targetNorm = Mathf.Clamp01(normalized);
        currentNorm = targetNorm;
        if (fillImage) fillImage.fillAmount = currentNorm;
        if (slowImage) slowImage.fillAmount = currentNorm;
        // 즉시 세팅 시에도 MAX 판정 반영
        CheckMaxState();
    }
}
