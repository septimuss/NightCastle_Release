using Asset.Scripts.Manager;
using System.Collections;
using TMPro;
using UnityEngine;

public class LastDaySceneManager : MonoBehaviour
{
    [Header("Sound")]
    public SoundController soundController;
    [Header("UI References")]
    public GameObject mask;  // 마스크
    public CanvasGroup backgroundCanvasGroup;  // 배경 이미지용 캔버스 그룹
    public TMP_Text endingText;               // 엔딩 텍스트 표시용
    public CanvasGroup textCanvasGroup;       // 텍스트용 캔버스 그룹

    [Header("Fade Settings")]
    public float backFadeDuration = 10f;           // 배경 페이드 시간
    public float textFadeDuration = 1f;           // 텍스트 페이드 시간
    public float textDisplayDuration = 3f;    // 텍스트 표시 시간
    public float waitTimeAfterEnd = 2f;       // 종료 후 대기 시간

    [Header("UI Move (Optional)")]
    public RectTransform movingUI;   // 움직일 UI
    public Vector2 moveStart;        // 시작 anchoredPosition
    public Vector2 moveEnd;          // 종료 anchoredPosition
    public bool moveWithBackground = true; // 배경 페이드 동안 이동

    private Coroutine backgroundFadeCoroutine;
    private Coroutine textSequenceCoroutine;

    /// <summary>
    /// 엔딩 시퀀스 시작
    /// </summary>
    /// <param name="endingStringIds">표시할 문자열 ID 배열</param>
    public void StartEndingSequence(string[] endingStringIds)
    {
        mask.gameObject.SetActive(true);
        soundController.PlayBGM("ending");
        // 배경 페이드 인 시작
        backgroundFadeCoroutine = StartCoroutine(FadeBackgroundIn());

        // 텍스트 시퀀스 시작
        textSequenceCoroutine = StartCoroutine(DisplayTextSequence(endingStringIds));
    }

    /// <summary>
    /// 배경 페이드 인 코루틴
    /// </summary>
    // 배경 페이드 인 동안 UI를 함께 이동
    private IEnumerator FadeBackgroundIn()
    {
        backgroundCanvasGroup.alpha = 0f;
        float elapsed = 0f;

        // 이동 초기화
        if (moveWithBackground && movingUI != null)
            movingUI.anchoredPosition = moveStart;

        while (elapsed < backFadeDuration)
        {
            // 언스케일드 기준으로 연출 고정
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / backFadeDuration);

            backgroundCanvasGroup.alpha = Mathf.Lerp(0f, 1f, t);

            if (moveWithBackground && movingUI != null)
                movingUI.anchoredPosition = Vector2.LerpUnclamped(moveStart, moveEnd, t);

            yield return null;
        }
        backgroundCanvasGroup.alpha = 1f;
        if (moveWithBackground && movingUI != null)
            movingUI.anchoredPosition = moveEnd;
    }

    /// <summary>
    /// 배경 페이드 아웃 코루틴
    /// </summary>

    // 배경 페이드 아웃도 동일하게 언스케일드 처리 권장
    private IEnumerator FadeBackgroundOut()
    {
        float elapsed = 0f;
        float startAlpha = backgroundCanvasGroup.alpha;

        while (elapsed < backFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / backFadeDuration);
            backgroundCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
            yield return null;
        }

        backgroundCanvasGroup.alpha = 0f;
        yield return new WaitForSecondsRealtime(waitTimeAfterEnd);
        GameStateManager.Instance.activeState.SwitchState();
    }

    /// <summary>
    /// 텍스트 시퀀스 표시 코루틴
    /// </summary>
    /// <param name="stringIds">표시할 문자열 ID 배열</param>
    private IEnumerator DisplayTextSequence(string[] stringIds)
    {
        for (int i = 0; i < stringIds.Length; i++)
        {
            // Parser에서 텍스트 가져오기
            string textToDisplay = Parser.Instance.FindStringByEnum(stringIds[i]);

            // 텍스트 설정
            endingText.text = textToDisplay;

            // 텍스트 페이드 인
            yield return FadeTextIn();

            // 텍스트 표시 대기
            yield return new WaitForSeconds(textDisplayDuration);

            // 텍스트 페이드 아웃
            yield return FadeTextOut();
        }
        endingText.text = "";
        // 모든 텍스트 표시 완료 후 배경 페이드 아웃
        StartCoroutine(FadeBackgroundOut());
    }

    /// <summary>
    /// 텍스트 페이드 인 코루틴
    /// </summary>
    private IEnumerator FadeTextIn()
    {
        textCanvasGroup.alpha = 0f;
        float elapsed = 0f;
        while (elapsed < textFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            textCanvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / textFadeDuration);
            yield return null;
        }
        textCanvasGroup.alpha = 1f;
    }


    /// <summary>
    /// 텍스트 페이드 아웃 코루틴
    /// </summary>
    private IEnumerator FadeTextOut()
    {
        float elapsed = 0f;
        float startAlpha = textCanvasGroup.alpha;
        while (elapsed < textFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            textCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, elapsed / textFadeDuration);
            yield return null;
        }
        textCanvasGroup.alpha = 0f;
    }


    /// <summary>
    /// 엔딩 시퀀스 중단
    /// </summary>
    public void StopEndingSequence()
    {
        if (backgroundFadeCoroutine != null)
        {
            StopCoroutine(backgroundFadeCoroutine);
        }

        if (textSequenceCoroutine != null)
        {
            StopCoroutine(textSequenceCoroutine);
        }
    }
}