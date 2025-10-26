using UnityEngine;
using UnityEngine.UI;
using System;

public class StaminaGaugeUI : MonoBehaviour
{
    [Header("Images")]
    [SerializeField] private Image fillImage;
    [SerializeField] private Image backgroundImage;

    [Header("Fill Animation")]
    [SerializeField] private float lerpSpeed = 5f;
    private float targetFillAmount = 0f;
    private float currentFillAmount = 0f;

    [Header("MAX FX")]
    [Tooltip("MAX 도달 시 표시할 FX 오브젝트(예: 반짝 이미지 + Animator). 초기에는 비활성화 권장")]
    [SerializeField] private GameObject maxFxObject;
    [Tooltip("FX 재생용 Animator(옵션). 있으면 Trigger를 쏘고, 없으면 SetActive로만 표시")]
    [SerializeField] private Animator maxFxAnimator;
    [Tooltip("Animator에 설정된 Trigger 이름")]
    [SerializeField] private string maxFxTriggerName = "Play";
    [Tooltip("MAX 판정 임계치 (0~1)")]
    [Range(0.9f, 1f)][SerializeField] private float maxThreshold = 0.999f;
    [Tooltip("판정 깜빡임 방지용 히스테리시스. 임계치에서 이 값만큼 내려오면 다시 재생 허용")]
    [Range(0f, 0.1f)][SerializeField] private float hysteresis = 0.02f;
    [Tooltip("MAX 연속 유지 동안에는 1회만 재생")]
    [SerializeField] private bool playOncePerMax = true;

    private bool hasAnnouncedMax = false;

    public event Action OnMaxReached; // 외부에서 필요하면 구독
    public event Action OnMaxLost;

    private void Awake()
    {
        if (fillImage == null)
            fillImage = GetComponent<Image>();

        if (maxFxObject != null)
            maxFxObject.SetActive(false);
    }

    private void Update()
    {
        // 게이지 보간
        if (Mathf.Abs(currentFillAmount - targetFillAmount) > 0.01f)
        {
            currentFillAmount = Mathf.Lerp(currentFillAmount, targetFillAmount, lerpSpeed * Time.deltaTime);
            fillImage.fillAmount = currentFillAmount;
        }
        else
        {
            currentFillAmount = targetFillAmount;
            fillImage.fillAmount = currentFillAmount;
        }

        // MAX 상태 감지(히스테리시스 포함)
        CheckMaxState();
    }

    private void CheckMaxState()
    {
        // 올라가서 MAX 도달
        if (!hasAnnouncedMax && currentFillAmount >= maxThreshold)
        {
            hasAnnouncedMax = playOncePerMax ? true : false;
            PlayMaxFx();
            OnMaxReached?.Invoke();
        }
        // 내려와서 MAX 해제
        else if (currentFillAmount < Mathf.Clamp01(maxThreshold - hysteresis))
        {
            if (hasAnnouncedMax)
                OnMaxLost?.Invoke();

            hasAnnouncedMax = false; // 다시 MAX 진입 시 FX 재생 가능
            StopMaxFx();             // 필요 시 끄기(원한다면 유지하도록 변경 가능)
        }
    }

    private void PlayMaxFx()
    {
        if (maxFxObject == null)
            return;

        maxFxObject.SetActive(true);

        if (maxFxAnimator != null && !string.IsNullOrEmpty(maxFxTriggerName))
        {
            maxFxAnimator.ResetTrigger(maxFxTriggerName);
            maxFxAnimator.SetTrigger(maxFxTriggerName);
        }
    }

    private void StopMaxFx()
    {
        if (maxFxObject == null) return;

        // FX를 항상 끄고 싶다면 유지
        maxFxObject.SetActive(false);
    }

    public void SetFillAmount(float amount)
    {
        targetFillAmount = Mathf.Clamp01(amount);
    }

    public void SetFillAmountImmediate(float amount)
    {
        targetFillAmount = Mathf.Clamp01(amount);
        currentFillAmount = targetFillAmount;
        fillImage.fillAmount = currentFillAmount;

        // 즉시 세팅 시에도 MAX 판정 반영
        CheckMaxState();
    }
}
