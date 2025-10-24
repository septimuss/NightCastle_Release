using Asset.Scripts.Manager;
using System.Collections;
using TMPro;
using UnityEngine;

public class EndingSceneManager : MonoBehaviour
{
    [Header("Sound")]
    public SoundController soundController;

    [Header("UI References")]
    public GameObject mask;
    public CanvasGroup backgroundCanvasGroup;
    public TMP_Text endingText;
    public CanvasGroup textCanvasGroup;

    [Header("Fade Settings")]
    public float startDelayDuration = 10f;
    public float backFadeDuration = 10f;
    public float textFadeDuration = 1f;
    public float textDisplayDuration = 3f;
    public float waitTimeAfterEnd = 2f;

    [Header("Animation Objects (with Animator)")]
    [Tooltip("i번째 텍스트에 대응하는 애니메이터 포함 GameObject. Length는 stringIds와 동일 가정.")]
    [SerializeField] private GameObject[] animationObjects;
    [SerializeField] private bool deactivateAllOnStart = true; // 시작 시 모두 끄기

    private Coroutine textSequenceCoroutine;
    private int lastActiveIndex = -1;

    public void StartEndingSequence(string[] endingStringIds)
    {
        mask.gameObject.SetActive(true);

        if (deactivateAllOnStart)
            DeactivateAllAnimationObjects();

        textSequenceCoroutine = StartCoroutine(DisplayTextSequence(endingStringIds));
    }

    private IEnumerator DisplayTextSequence(string[] stringIds)
    {
        yield return new WaitForSeconds(startDelayDuration);
        soundController.PlayBGM("ending");
        // stringIds.Length == animationObjects.Length 가정
        for (int i = 0; i < stringIds.Length; i++)
        {
            // 1) 텍스트 세팅
            string textToDisplay = Parser.Instance.FindStringByEnum(stringIds[i]);
            endingText.text = textToDisplay;

            // 2) 텍스트 페이드 인
            yield return FadeTextIn();

            // 3) (중요) Wait 전에 애니메이션 오브젝트 활성화
            ActivateOnly(i);

            // 4) 텍스트 표시 유지
            yield return new WaitForSeconds(textDisplayDuration);

            // 5) 텍스트 페이드 아웃
            yield return FadeTextOut();
        }
        // 모든 애니메이션 오브젝트 끄기
        DeactivateAllAnimationObjects();
        // 마지막 정리 & 타이틀로 복귀
        endingText.text = "";
        StartCoroutine(FadeBackgroundOut());
    }

    // ---- Helpers ----

    private void ActivateOnly(int index)
    {
        // 이전 활성 오브젝트 끄기
        if (lastActiveIndex >= 0 && lastActiveIndex < (animationObjects?.Length ?? 0))
        {
            var prev = animationObjects[lastActiveIndex];
            if (prev != null && prev.activeSelf) prev.SetActive(false);
        }

        // 현재 인덱스 켜기
        if (animationObjects != null && index >= 0 && index < animationObjects.Length)
        {
            var go = animationObjects[index];
            if (go != null && !go.activeSelf) go.SetActive(true);
            lastActiveIndex = index;
        }
        else
        {
            Debug.LogWarning($"[EndingSceneManager] animationObjects 인덱스 범위 오류: {index}");
        }
    }

    private void DeactivateAllAnimationObjects()
    {
        if (animationObjects == null) return;
        for (int i = 0; i < animationObjects.Length; i++)
        {
            if (animationObjects[i] != null)
                animationObjects[i].SetActive(false);
        }
        lastActiveIndex = -1;
    }

    private IEnumerator FadeTextIn()
    {
        textCanvasGroup.alpha = 0f;
        float t = 0f;
        while (t < textFadeDuration)
        {
            t += Time.unscaledDeltaTime;
            textCanvasGroup.alpha = Mathf.Lerp(0f, 1f, t / textFadeDuration);
            yield return null;
        }
        textCanvasGroup.alpha = 1f;
    }

    private IEnumerator FadeTextOut()
    {
        float start = textCanvasGroup.alpha;
        float t = 0f;
        while (t < textFadeDuration)
        {
            t += Time.unscaledDeltaTime;
            textCanvasGroup.alpha = Mathf.Lerp(start, 0f, t / textFadeDuration);
            yield return null;
        }
        textCanvasGroup.alpha = 0f;
    }

    private IEnumerator FadeBackgroundOut()
    {
        float start = backgroundCanvasGroup.alpha;
        float t = 0f;
        while (t < backFadeDuration)
        {
            t += Time.unscaledDeltaTime;
            backgroundCanvasGroup.alpha = Mathf.Lerp(start, 0f, t / backFadeDuration);
            yield return null;
        }
        backgroundCanvasGroup.alpha = 0f;

        yield return new WaitForSecondsRealtime(waitTimeAfterEnd);
        GameStateManager.Instance.activeState.SwitchState();
    }
}
