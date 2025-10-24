using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class ImageFlash : MonoBehaviour
{
    [Header("점멸 설정")]
    [SerializeField] private float flashDuration = 0.5f; // 한 번의 점멸 지속 시간
    [SerializeField] private int flashCount = 3; // 점멸 횟수 (0이면 무한 반복)
    [SerializeField] private Color flashColor = Color.white; // 점멸 색상
    [SerializeField] private AnimationCurve flashCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f); // 점멸 커브

    [Header("자동 실행")]
    [SerializeField] private bool autoStart = false; // 시작 시 자동 점멸
    [SerializeField] private float autoStartDelay = 0f; // 자동 실행 딜레이

    private Image targetImage;
    private Color originalColor;
    private bool isFlashing = false;

    private void Awake()
    {
        // Image 컴포넌트 자동 찾기
        targetImage = GetComponent<Image>();
        if (targetImage == null)
        {
            Debug.LogError("ImageFlash: Image 컴포넌트를 찾을 수 없습니다!");
            enabled = false;
            return;
        }

        // 원본 색상 저장
        originalColor = targetImage.color;
    }

    private void OnEnable()
    {
        if (autoStart)
        {
            if (autoStartDelay > 0f)
                StartCoroutine(DelayedAutoFlash());
            else
                StartFlash();
        }
    }
    private void OnDisable()
    {
        StopFlash();
    }

    private IEnumerator DelayedAutoFlash()
    {
        yield return new WaitForSeconds(autoStartDelay);
        StartFlash();
    }

    /// <summary>
    /// 점멸 시작
    /// </summary>
    public void StartFlash()
    {
        if (isFlashing)
        {
            StopFlash(); // 기존 점멸 중지 후 새로 시작
        }

        StartCoroutine(FlashCoroutine());
    }

    /// <summary>
    /// 점멸 중지
    /// </summary>
    public void StopFlash()
    {
        if (!isFlashing) return;

        StopAllCoroutines();
        isFlashing = false;
        targetImage.color = originalColor;
    }

    /// <summary>
    /// 설정 변경 후 점멸 (런타임에서 호출 가능)
    /// </summary>
    public void StartFlash(int count, float duration, Color color)
    {
        if (isFlashing)
        {
            StopFlash(); // 기존 점멸 중지 후 새로 시작
        }

        flashCount = count;
        flashDuration = duration;
        flashColor = color;
        StartFlash();
    }

    /// <summary>
    /// 한 번만 점멸 (즉시 실행)
    /// </summary>
    public void FlashOnce()
    {
        if (isFlashing)
        {
            StopFlash(); // 기존 점멸 중지 후 새로 시작
        }

        StartCoroutine(SingleFlashCoroutine());
    }

    private IEnumerator FlashCoroutine()
    {
        isFlashing = true;

        // flashCount가 0이면 무한 반복
        if (flashCount <= 0)
        {
            while (isFlashing)
            {
                // 원본 색상에서 점멸 색상으로
                yield return StartCoroutine(ColorTransition(originalColor, flashColor, flashDuration * 0.5f));

                // 점멸 색상에서 원본 색상으로
                yield return StartCoroutine(ColorTransition(flashColor, originalColor, flashDuration * 0.5f));

                // 점멸 간 간격
                yield return new WaitForSecondsRealtime(0.1f);
            }
        }
        else
        {
            // 지정된 횟수만큼 점멸
            for (int i = 0; i < flashCount; i++)
            {
                // 원본 색상에서 점멸 색상으로
                yield return StartCoroutine(ColorTransition(originalColor, flashColor, flashDuration * 0.5f));

                // 점멸 색상에서 원본 색상으로
                yield return StartCoroutine(ColorTransition(flashColor, originalColor, flashDuration * 0.5f));

                // 점멸 간 간격 (마지막 점멸이 아닌 경우)
                if (i < flashCount - 1)
                {
                    yield return new WaitForSecondsRealtime(0.1f);
                }
            }

            isFlashing = false;
        }
    }

    private IEnumerator SingleFlashCoroutine()
    {
        isFlashing = true;

        // 원본 색상에서 점멸 색상으로
        yield return StartCoroutine(ColorTransition(originalColor, flashColor, flashDuration * 0.5f));

        // 점멸 색상에서 원본 색상으로
        yield return StartCoroutine(ColorTransition(flashColor, originalColor, flashDuration * 0.5f));

        isFlashing = false;
    }

    private IEnumerator ColorTransition(Color fromColor, Color toColor, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = flashCurve.Evaluate(elapsed / duration);
            targetImage.color = Color.Lerp(fromColor, toColor, t);
            yield return null;
        }

        targetImage.color = toColor;
    }

    /// <summary>
    /// 원본 색상 재설정 (런타임에서 Image 색상이 변경된 경우)
    /// </summary>
    public void UpdateOriginalColor()
    {
        if (!isFlashing)
        {
            originalColor = targetImage.color;
        }
    }

    /// <summary>
    /// 점멸 중인지 확인
    /// </summary>
    public bool IsFlashing => isFlashing;
}