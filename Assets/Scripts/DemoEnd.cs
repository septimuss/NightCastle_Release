using Asset.Scripts.Manager;
using TMPro;
using UnityEngine;

public class DemoEnd : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup backgroundCanvas;  // 배경 캔버스(페이드 1 -> 0.5)
    [SerializeField] private CanvasGroup textCanvas;        // 텍스트 캔버스(페이드 0 -> 1)
    [SerializeField] private TMP_Text endText;              // 표시할 TMP Text

    [Header("Localization")]
    [SerializeField] private string stringId;               // Parser에서 조회할 String ID

    [Header("Timing")]
    [SerializeField] private float delayTime = 2f;          // 배경 페이드 시간 (1 -> 0)
    [SerializeField] private float textTime = 1.2f;         // 텍스트 캔버스 페이드 시간 (0 -> 1)
    [SerializeField] private float waitAfterText = 1.0f;    // 텍스트 완전 표시 후 대기 시간

    [Header("Options")]
    [SerializeField] private bool useUnscaledTime = true;   // 타임스케일 무시 여부

    private void Reset()
    {
        // 에디터에서 추가 시 기본값 정리
        delayTime = 2f;
        textTime = 1.2f;
        waitAfterText = 1f;
        useUnscaledTime = true;
    }

    private void Awake()
    {
        // 초기 알파 보정
        if (backgroundCanvas != null) backgroundCanvas.alpha = 1f;
        if (textCanvas != null) textCanvas.alpha = 0f;
    }

    private void Start()
    {
        StartCoroutine(RunSequence());
    }

    private System.Collections.IEnumerator RunSequence()
    {
        // 1) 배경 캔버스 1 -> 0.5 (delayTime)
        if (backgroundCanvas != null && delayTime > 0f)
            yield return FadeCanvas(backgroundCanvas, 1f, 0f, delayTime);
        else if (backgroundCanvas != null)
            backgroundCanvas.alpha = 0.5f;

        // 2) 문자열 세팅
        if (endText != null)
        {
            try
            {
                endText.text = Parser.Instance.FindStringByEnum(stringId);
            }
            catch
            {
                // Parser 실패 시 안전망
                endText.text = string.IsNullOrEmpty(stringId) ? "(no stringId)" : stringId;
            }
        }

        // 3) 텍스트 캔버스 0 -> 1 (textTime)
        if (textCanvas != null && textTime > 0f)
            yield return FadeCanvas(textCanvas, 0f, 1f, textTime);
        else if (textCanvas != null)
            textCanvas.alpha = 1f;

        // 4) 완전 표시 후 대기 -> 타이틀 상태 전환
        if (waitAfterText > 0f)
            yield return WaitForSecondsX(waitAfterText);

        // 상태 전환
        if (GameStateManager.Instance != null && GameStateManager.Instance.activeState != null)
        {
            GameStateManager.Instance.activeState.SwitchState();
        }
        else
        {
            Debug.LogWarning("[DemoEnd] GameStateManager or activeState is null.");
        }
    }

    private System.Collections.IEnumerator FadeCanvas(CanvasGroup cg, float from, float to, float duration)
    {
        if (cg == null)
            yield break;

        cg.alpha = from;
        float t = 0f;
        while (t < duration)
        {
            t += DeltaTime();
            float p = Mathf.Clamp01(t / duration);
            cg.alpha = Mathf.Lerp(from, to, p);
            yield return null;
        }
        cg.alpha = to;
    }

    private float DeltaTime()
    {
        return useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
    }

    private System.Collections.IEnumerator WaitForSecondsX(float seconds)
    {
        if (useUnscaledTime)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end) yield return null;
        }
        else
        {
            yield return new WaitForSeconds(seconds);
        }
    }
}
