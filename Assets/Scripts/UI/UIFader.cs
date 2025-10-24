using UnityEngine;

public class UIFader : MonoBehaviour
{
    public CanvasGroup canvasGroup;
    public float fadeDuration = 1f;   // 알파 변화 소요 시간
    public bool loop = true;          // true = 무한순환, false = 한번만 실행
    public bool fadeIn = false;       // true면 0→1, false면 1→0

    private void Start()
    {
        if (canvasGroup != null)
        {
            if (loop)
                StartCoroutine(FadeLoop());
            else
                StartCoroutine(DoOneFade());
        }
    }

    // 무한 순환
    private System.Collections.IEnumerator FadeLoop()
    {
        while (true)
        {
            yield return StartCoroutine(Fade(1f, 0f));
            yield return StartCoroutine(Fade(0f, 1f));
        }
    }

    // 한번만 실행
    private System.Collections.IEnumerator DoOneFade()
    {
        if (fadeIn)
            yield return StartCoroutine(Fade(0f, 1f));
        else
            yield return StartCoroutine(Fade(1f, 0f));
    }

    // 페이드 처리
    private System.Collections.IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;
        canvasGroup.alpha = from;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, elapsed / fadeDuration);
            yield return null;
        }

        canvasGroup.alpha = to; // 최종 값 보정
    }
}
