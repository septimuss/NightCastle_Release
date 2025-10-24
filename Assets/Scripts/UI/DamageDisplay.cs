using System.Collections;
using UnityEngine;
using TMPro;

public class DamageDisplay : PoolAble
{
    [HideInInspector]
    public TextMeshPro text;
    [HideInInspector]
    public MeshRenderer meshRender;

    [Header("이동 설정")]
    public float moveUpDistance = 2f; // 상승할 거리
    public float moveDuration = 1.5f; // 이동 및 페이드아웃 시간

    private Coroutine animationCoroutine;

    private void Awake()
    {
        if (TryGetComponent(out TextMeshPro _text))
        {
            text = _text;
        }
    }

    private void LateUpdate()
    {
        if (transform.parent != null)
        {
            transform.localScale = new Vector2(Mathf.Sign(transform.parent.localScale.x), 1f);
        }
    }

    public void FadeOut()
    {
        // 기존 애니메이션 중단
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }

        // 초기값 설정
        text.alpha = 1f;

        // 새 애니메이션 시작
        animationCoroutine = StartCoroutine(MoveUpAndFadeOut());
    }

    private IEnumerator MoveUpAndFadeOut()
    {
        Vector3 startPosition = transform.localPosition;
        Vector3 endPosition = startPosition + Vector3.up * moveUpDistance;
        float startAlpha = text.alpha;
        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / moveDuration;

            // 위쪽으로 이동
            transform.localPosition = Vector3.Lerp(startPosition, endPosition, t);

            // 페이드 아웃 (후반부에 더 빠르게)
            float alphaT = 1f - Mathf.Pow(t, 2f); // 제곱으로 더 빠른 페이드
            text.alpha = Mathf.Lerp(0f, startAlpha, alphaT);

            yield return null;
        }

        // 정확한 최종값 설정
        transform.localPosition = endPosition;
        text.alpha = 0f;

        CleanUp();
    }

    private void CleanUp()
    {
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
            animationCoroutine = null;
        }

        gameObject.transform.SetParent(null);
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
            animationCoroutine = null;
        }
    }
}